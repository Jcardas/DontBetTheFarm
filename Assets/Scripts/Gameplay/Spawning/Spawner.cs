using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Runs a wave's mothership route, spawns enemies from active SpawnPlatforms, and applies the cloak effect.
/// Place it on each alien mothership; WaveManager supplies wave settings and AbductionManager handles returned enemies.
/// </summary>
public class Spawner : MonoBehaviour
{
    [Header("Spawn Platforms")]
    [Tooltip("Platforms visited in order while spawning. Inactive or unassigned platforms are skipped.")]
    public SpawnPlatform[] platforms;

    [Tooltip("Effect played when an alien is beamed down at a platform.")]
    public GameObject beamEffectPrefab;

    [Header("Mothership Presentation")]
    [Min(0f), Tooltip("Vertical offset of the mothership while it flies between platforms.")]
    public float flightHeight = 5f;

    [Tooltip("Whether the mothership starts hidden. It is revealed or hidden by the day/night cycle.")]
    public bool isCloaked = true;

    [Min(0f), Tooltip("Seconds for the mothership to transition between cloaked and visible.")]
    public float timeToCloak = 2.0f;

    private WaveManager waveManager;
    private Wave currentWave;
    private bool isSpawning = false;
    private float waitTimeIfOverEnemies = 0.1f;

    private Renderer[] cachedRenderers;
    private MaterialPropertyBlock propBlock;
    private Coroutine nightCoroutine;
    private Coroutine cloakCoroutine;
    private float currentCloakAmount;

    private static readonly int CloakAmountID = Shader.PropertyToID("_CloakAmount");

    private void Awake()
    {
        cachedRenderers = GetComponentsInChildren<Renderer>();
        propBlock = new MaterialPropertyBlock();

        currentCloakAmount = isCloaked ? 1.05f : 0f;
        ApplyCloakShaderValue(currentCloakAmount);
        SetRenderersEnabled(!isCloaked);
    }

    public void StartNightRoutine(Wave wave, WaveManager manager)
    {
        if (platforms == null || platforms.Length == 0)
        {
            Debug.LogWarning(gameObject.name + ": No platforms assigned to Spawner.");
            return;
        }

        StopSpawning();
        currentWave = wave;
        waveManager = manager;
        isSpawning = true;

        nightCoroutine = StartCoroutine(NightRoutine());
    }

    private SpawnPlatform GetNextActivePlatform(ref int currentIndex)
    {
        int startIndex = currentIndex;

        do
        {
            currentIndex = (currentIndex + 1) % platforms.Length;
            if (platforms[currentIndex] != null && platforms[currentIndex].isActive)
            {
                return platforms[currentIndex];
            }
        }
        while (currentIndex != startIndex);

        return null;
    }

    public void StopSpawning()
    {
        isSpawning = false;
        if (nightCoroutine != null)
        {
            StopCoroutine(nightCoroutine);
            nightCoroutine = null;
        }
    }

    public void SetCloak(bool cloak)
    {
        if (isCloaked == cloak) return;
        isCloaked = cloak;

        if (cloakCoroutine != null)
        {
            StopCoroutine(cloakCoroutine);
        }

        float targetValue = isCloaked ? 1.05f : 0f;
        cloakCoroutine = StartCoroutine(AnimateCloak(targetValue, disableRenderersOnComplete: isCloaked));
    }
    private IEnumerator AnimateCloak(float targetValue, bool disableRenderersOnComplete)
    {
        // Make sure renderers are visible before uncloaking (or while dissolving out)
        SetRenderersEnabled(true);

        float startValue = currentCloakAmount;
        float elapsed = 0f;

        // Scale duration proportionally if interrupted mid-transition
        float remainingFraction = Mathf.Abs(targetValue - startValue) / 1.05f;
        float duration = timeToCloak * remainingFraction;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = duration > 0f ? Mathf.Clamp01(elapsed / duration) : 1f;
            currentCloakAmount = Mathf.SmoothStep(startValue, targetValue, t);
            ApplyCloakShaderValue(currentCloakAmount);
            yield return null;
        }

        currentCloakAmount = targetValue;
        ApplyCloakShaderValue(currentCloakAmount);

        if (disableRenderersOnComplete)
        {
            SetRenderersEnabled(false);
        }

        cloakCoroutine = null;
    }

    private void SetRenderersEnabled(bool state)
    {
        if (cachedRenderers == null) return;

        foreach (Renderer rend in cachedRenderers)
        {
            if (rend != null)
            {
                rend.enabled = state;
            }
        }
    }

    private void ApplyCloakShaderValue(float value)
    {
        if (cachedRenderers == null) return;

        foreach (Renderer rend in cachedRenderers)
        {
            if (rend == null) continue;
            rend.GetPropertyBlock(propBlock);
            propBlock.SetFloat(CloakAmountID, value);
            rend.SetPropertyBlock(propBlock);
        }
    }


    private IEnumerator NightRoutine()
    {
        int platformIndex;
        platformIndex = 0;

        while (isSpawning)
        {
            SpawnPlatform target;
            target = GetNextActivePlatform(ref platformIndex);

            if (target != null)
            {
                yield return StartCoroutine(FlyToPosistion(target.transform.position + Vector3.up * flightHeight));
                if (AbductionManager.Instance != null) AbductionManager.Instance.ReturnStolen(target, beamEffectPrefab, waveManager);

                for (int i = 0 ; i < currentWave.batchSize; i++)
                {
                    if(!isSpawning) yield break;

                    while (waveManager.GetActiveAlienCount() >= currentWave.maxOnScreenEnemies && isSpawning)
                    {
                        yield return new WaitForSeconds(waitTimeIfOverEnemies);
                    }

                    if (!isSpawning) yield break;

                    SpawnAlien(target);
                    yield return new WaitForSeconds(currentWave.spawnDelay);
                }
            }
            else
            {
                yield return new WaitForSeconds(1f);
            }
        }
    }

    private void SpawnAlien(SpawnPlatform platform)
    {
        if (platform != null && currentWave != null)
        {
            bool isSpecialEnemy = waveManager.TryGetSpecialEnemyPrefab(out GameObject specialPrefab);
            GameObject enemyPrefab = isSpecialEnemy ? specialPrefab : waveManager.BaseAlienPrefab;

            if (enemyPrefab == null)
            {
                Debug.LogWarning("No base alien prefab is assigned to the WaveManager.", waveManager);
                return;
            }

            Vector3 spawnPosition = platform.GetRandomSpawnPosition();

            if (beamEffectPrefab != null)
            {
                Vector3 beamSpawnPosition = spawnPosition;
                beamSpawnPosition.y -= 2.5f;
                Instantiate(beamEffectPrefab, beamSpawnPosition, Quaternion.identity);
            }
            
            GameObject enemyObj = Instantiate(enemyPrefab, spawnPosition, platform.transform.rotation);
            Creature enemy = enemyObj.GetComponent<Creature>();


            if (enemy != null)
            {
                if (isSpecialEnemy && enemy is Animal animal)
                    animal.MarkAsRecruitableEnemy();
                else if (!isSpecialEnemy)
                    waveManager.ConfigureStandardAlien(enemy, currentWave);

                enemy.PlayBeamDownSound();
                enemy.SetDespawnPoint(spawnPosition);
                waveManager.RegisterEnemy(enemy);
            }
        }
    }

    private IEnumerator FlyToPosistion(Vector3 targetPosition)
    {
        if (currentWave.flightTime <= 0.001f)
        {
            transform.position = targetPosition;
            yield break;
        }

        Vector3 startPosition = transform.position;
        float elapsed = 0f;

        while (elapsed < currentWave.flightTime)
        {
            elapsed += Time.deltaTime;
            transform.position = Vector3.Lerp(startPosition, targetPosition, elapsed / currentWave.flightTime);
            yield return null;
        }

        transform.position = targetPosition;
    }
}
