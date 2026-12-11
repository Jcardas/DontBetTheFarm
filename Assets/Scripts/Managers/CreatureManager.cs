using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Maintains team-indexed creature lookups and the list of aliens captured for barn research.
/// Creature registers with it during its lifecycle, while Alien target searches and the player saucer query its collections.
/// </summary>
public class CreatureManager : MonoBehaviour
{
    public static CreatureManager Instance { get; private set; }

    // Bucket by team to eliminate checking friendly units entirely
    private readonly Dictionary<GameConstants.Team, List<Creature>> creaturesByTeam = new();
    
    private List<Creature> capturedAliens = new();
    
    public static Transform AnimalContainer { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    // Ensure that the instance is set in Start() as well, in case Awake() is called before this script is initialized.
    private void Start()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    public void Register(Creature creature)
    {
        if (!creaturesByTeam.TryGetValue(creature.Team, out var list))
        {
            list = new List<Creature>();
            creaturesByTeam[creature.Team] = list;
        }

        if (!list.Contains(creature))
            list.Add(creature);
    }

    public void Unregister(Creature creature)
    {
        if (creaturesByTeam.TryGetValue(creature.Team, out var list))
        {
            list.Remove(creature);
        }
    }

    // Every creature hostile to `myTeam`, standing or not.
    public IEnumerable<Creature> GetEnemies(GameConstants.Team myTeam)
    {
        foreach (var pair in creaturesByTeam)
            if (GameConstants.IsHostile(myTeam, pair.Key))
                foreach (var creature in pair.Value)
                    yield return creature;
    }

    /// <summary>
    /// Finds the closest standing enemy to `fromPos` within `radius` of `guardPost`.
    /// </summary>
    public Creature GetNearestEnemy(GameConstants.Team myTeam, Vector3 fromPos, Vector3 guardPost, float radius, bool canTargetAirborne = true)
    {
        Creature best = null;
        float bestDistance = float.MaxValue;

        // Iterate over opposing teams only
        foreach (var pair in creaturesByTeam)
        {
            // Skip friendly or neutral factions
            if (!GameConstants.IsHostile(myTeam, pair.Key)) continue;

            var enemies = pair.Value;
            for (int i = 0; i < enemies.Count; i++)
            {
                var enemy = enemies[i];
                if (enemy == null || enemy.Down || enemy.Body == null) continue;
                if (!canTargetAirborne && enemy.IsAirborne) continue;

                if (Reach.Gap(guardPost, enemy.Body) > radius) continue;

                float dist = Reach.Gap(fromPos, enemy.Body);
                if (dist < bestDistance)
                {
                    best = enemy;
                    bestDistance = dist;
                }
            }
        }

        return best;
    }
    
    public void RegisterCapturedAlien(Creature alien)
    {
        if (!capturedAliens.Contains(alien))
            capturedAliens.Add(alien);
    }
    
    public void UnregisterCapturedAlien(Creature alien)
    {
        capturedAliens.Remove(alien);
    }
    
    public List<Creature> GetCapturedAliens()
    {
        return new List<Creature>(capturedAliens);
    }
}