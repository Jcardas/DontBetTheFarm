using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Selects wave configurations, tracks active enemies, and directs motherships to spawn each night's enemies.
/// Add it to the gameplay scene and assign Wave entries, Spawner instances, and the standard alien prefab.
/// </summary>
public class WaveManager : MonoBehaviour
{
    public static WaveManager Instance { get; private set; }

    [Header("Wave Progression")]
    [Tooltip("Waves are played in order and repeat from the first entry after the last wave.")]
    public Wave[] waves;

    [Header("Motherships")]
    [Tooltip("Ships that execute each wave's spawn pacing and spawn aliens from their active platforms.")]
    public Spawner[] motherships; // Alien Motherships that will spawn the waves

    [Header("Standard Alien")]
    [Tooltip("Prefab used for standard enemies. Their mutations and difficulty are configured from the current wave.")]
    [SerializeField] private GameObject baseAlienPrefab;
    public GameObject BaseAlienPrefab => baseAlienPrefab;

    private readonly List<Creature> activeEnemies = new();
    private readonly List<(float time, GameObject prefab)> specialSpawnSchedule = new();
    private int nextSpecialSpawn;
    private float waveStartedAt;
    
    private int _wavesStarted;
    public static event Action<int> OnWaveStarted;
    public static event Action<int> OnAllWavesCleared;

    private static readonly SlotType[] MutationSlots =
        { SlotType.Head, SlotType.Back, SlotType.Limbs, SlotType.Tail };

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    public void SpawnWave(int currentDay)
    {
        _wavesStarted++;
        OnWaveStarted?.Invoke(_wavesStarted);

        if (waves == null || waves.Length == 0)
        {
            Debug.LogWarning("No waves defined in WaveManager.");
            return;
        }

        activeEnemies.Clear();
        specialSpawnSchedule.Clear();
        nextSpecialSpawn = 0;
        waveStartedAt = Time.time;

        int waveIndex = (_wavesStarted - 1) % waves.Length;
        Wave currentWave = waves[waveIndex];

        PrepareSpecialSpawnSchedule(currentWave);

        foreach (Spawner ship in motherships)
        {
            if (ship != null)
            {
                ship.StartNightRoutine(currentWave, this);
            }
        }
    }

    private void PrepareSpecialSpawnSchedule(Wave wave)
    {
        List<GameObject> prefabs = new();
        if (wave.specialEnemyPool != null)
        {
            foreach (SpecialWaveEnemy special in wave.specialEnemyPool)
            {
                if (special == null || special.enemyPrefab == null) continue;
                for (int i = 0; i < Mathf.Max(0, special.number); i++)
                    prefabs.Add(special.enemyPrefab);
            }
        }

        if (prefabs.Count == 0) return;

        for (int i = prefabs.Count - 1; i > 0; i--)
        {
            int swapIndex = UnityEngine.Random.Range(0, i + 1);
            (prefabs[i], prefabs[swapIndex]) = (prefabs[swapIndex], prefabs[i]);
        }

        float nightDuration = TimeManager.Instance != null
            ? TimeManager.Instance.NightDurationSeconds
            : 60f;

        for (int i = 0; i < prefabs.Count; i++)
        {
            float interval = nightDuration / prefabs.Count;
            float spawnTime = (i + UnityEngine.Random.Range(0.2f, 0.8f)) * interval;
            specialSpawnSchedule.Add((spawnTime, prefabs[i]));
        }
    }

    public void RegisterEnemy(Creature enemy)
    {
        if (enemy == null) return;

        if (!activeEnemies.Contains(enemy))
            activeEnemies.Add(enemy);

        if (enemy is Animal animal && animal.Team != GameConstants.Team.Alien)
        {
            if (AbductionManager.Instance != null)
            {
                AbductionManager.Instance.EnrollMindControlledAnimal(animal);
            }
            else
            {
                animal.SetTeam(GameConstants.Team.Alien);
                if (animal.TryGetComponent(out Selectable selectable))
                    selectable.enabled = false;
            }
        }
    }

    public void UnregisterEnemy(Creature enemy) => activeEnemies.Remove(enemy);

    public bool TryGetSpecialEnemyPrefab(out GameObject prefab)
    {
        if (nextSpecialSpawn < specialSpawnSchedule.Count &&
            Time.time - waveStartedAt >= specialSpawnSchedule[nextSpecialSpawn].time)
        {
            prefab = specialSpawnSchedule[nextSpecialSpawn++].prefab;
            return true;
        }

        prefab = null;
        return false;
    }

    public void ConfigureStandardAlien(Creature creature, Wave wave)
    {
        if (creature == null || wave == null) return;

        creature.SetTeam(GameConstants.Team.Alien);
        if (!creature.TryGetComponent(out CreatureMutator mutator)) return;

        int baseRating = creature.BaseDifficultyRating;
        int maxRating = Mathf.Max(baseRating, wave.difficultyRating);
        int targetRating = UnityEngine.Random.Range(baseRating, maxRating + 1);
        int currentRating = baseRating;
        HashSet<MutationData> appliedMutations = new();
        HashSet<SlotType> occupiedSlots = new();

        while (currentRating < targetRating &&
               TryChooseMutation(wave, mutator, appliedMutations, occupiedSlots, currentRating, targetRating,
                   out MutationData mutation, out SlotType slot))
        {
            mutator.EquipMutation(mutation, slot);
            appliedMutations.Add(mutation);
            occupiedSlots.Add(slot);
            currentRating += mutation.difficultyRating;
        }
    }

    private static bool TryChooseMutation(
        Wave wave,
        CreatureMutator mutator,
        HashSet<MutationData> appliedMutations,
        HashSet<SlotType> occupiedSlots,
        int currentRating,
        int targetRating,
        out MutationData selectedMutation,
        out SlotType selectedSlot)
    {
        List<WaveMutation> eligible = new();
        Dictionary<WaveMutation, List<SlotType>> availableSlots = new();
        int totalWeight = 0;

        if (wave.mutationPool != null)
        {
            foreach (WaveMutation entry in wave.mutationPool)
            {
                if (entry == null || entry.mutation == null || entry.weight <= 0 ||
                    entry.mutation.difficultyRating <= 0 ||
                    appliedMutations.Contains(entry.mutation) ||
                    currentRating + entry.mutation.difficultyRating > targetRating)
                    continue;

                List<SlotType> slots = MutationSlots
                    .Where(slot => !occupiedSlots.Contains(slot) && mutator.CanEquip(entry.mutation, slot))
                    .ToList();
                if (slots.Count == 0) continue;

                eligible.Add(entry);
                availableSlots.Add(entry, slots);
                totalWeight += entry.weight;
            }
        }

        if (totalWeight <= 0)
        {
            selectedMutation = null;
            selectedSlot = SlotType.None;
            return false;
        }

        int roll = UnityEngine.Random.Range(0, totalWeight);
        WaveMutation selectedEntry = eligible[0];
        foreach (WaveMutation entry in eligible)
        {
            roll -= entry.weight;
            if (roll < 0)
            {
                selectedEntry = entry;
                break;
            }
        }

        selectedMutation = selectedEntry.mutation;
        List<SlotType> slotsForEntry = availableSlots[selectedEntry];
        selectedSlot = slotsForEntry[UnityEngine.Random.Range(0, slotsForEntry.Count)];
        return true;
    }

    public int GetActiveAlienCount()
    {
        activeEnemies.RemoveAll(enemy => enemy == null || enemy.Down);
        return activeEnemies.Count;
    }

    public void RetreatWave()
    {
        foreach (Spawner ship in motherships)
        {
            if (ship != null)
            {
                ship.StopSpawning();
            }
        }

        foreach (Creature enemy in activeEnemies)
        {
            if (enemy != null && !enemy.Down)
            {
                enemy.Retreat();
            }
        }
        
        // TimeManager calls RetreatWave() at 6am when night ends.
        // If we just survived the final wave, trigger victory immediately!
        if (waves != null && waves.Length > 0 && _wavesStarted >= waves.Length)
        {
            OnAllWavesCleared?.Invoke(_wavesStarted);
        }
    }

    public void CloakMotherships()
    {
        foreach (Spawner ship in motherships)
        {
            if (ship != null)
            {
                ship.SetCloak(true);
            }
        }
    }

    public void UncloakMotherships()
    {
        foreach (Spawner ship in motherships)
        {
            if (ship != null)
            {
                ship.SetCloak(false);
            }
        }
    }
}
