using UnityEngine;


/// <summary>
/// Configuration for a special enemy prefab and how many copies are scheduled during a wave.
/// WaveManager expands each entry into randomized spawn times across the night.
/// </summary>
[System.Serializable]
public class SpecialWaveEnemy
{
    [Tooltip("Creature prefab to spawn as a special enemy. Special animal prefabs can be recruited after revival.")]
    public GameObject enemyPrefab;

    [Min(0), Tooltip("Number of this special enemy scheduled throughout the night.")]
    public int number = 1;
}

/// <summary>
/// Legacy standard-enemy entry retained so older serialized wave data can still be read.
/// Current runtime composition uses Wave.mutationPool and the standard alien prefab instead.
/// </summary>
[System.Serializable]
public class BasicWaveEnemy
{
    [Tooltip("Legacy field retained for old scene data. Runtime wave spawning uses the mutation pool.")]
    public GameObject enemyPrefab;

    [Tooltip("Legacy field retained for old scene data. Runtime wave spawning uses the mutation pool.")]
    public int weight = 1;
}

/// <summary>
/// Weighted mutation choice available to standard aliens in a wave.
/// WaveManager filters entries by difficulty and open creature sockets before choosing one.
/// </summary>
[System.Serializable]
public class WaveMutation
{
    [Tooltip("Mutation that may be equipped by standard aliens in this wave.")]
    public MutationData mutation;

    [Min(0), Tooltip("Relative chance of choosing this mutation compared with other eligible mutations in this wave.")]
    public int weight = 1;
}

/// <summary>
/// Serializable Inspector data for one night of special enemies, mutation difficulty, and spawn pacing.
/// WaveManager selects these entries in order and passes the active settings to each configured Spawner.
/// </summary>
[System.Serializable]
public class Wave
{
    [Header("Wave Identity and Difficulty")]
    [Tooltip("Editor-facing name used to identify this wave in the Wave Manager.")]
    public string waveName;

    [Header("Special Enemies")]
    [Tooltip("Special enemies scheduled at randomized times across the night, rather than only at its start.")]
    public SpecialWaveEnemy[] specialEnemyPool;

    [Header("Standard Alien Mutations")]
    [Tooltip("Mutations available to standard aliens. Eligible entries are chosen by relative weight, subject to available slots and the difficulty cap.")]
    public WaveMutation[] mutationPool;

    [Tooltip("Maximum target difficulty rating for a standard alien. Its target is randomly selected from its base rating up to this value; mutation ratings count toward that target.")]
    [Min(0)] public int difficultyRating = 1;

    // Kept hidden so existing sandbox scene data still deserializes; runtime spawning uses mutationPool.
    [Tooltip("Legacy serialized field retained for older wave assets; runtime spawning now uses mutationPool.")]
    [HideInInspector] public BasicWaveEnemy[] enemyPool;

    [Header("Spawn Pacing")]
    [Min(0f), Tooltip("Seconds between aliens spawned in one batch.")]
    public float spawnDelay = 0.5f;

    [Min(0), Tooltip("Number of standard aliens spawned at each active platform visit.")]
    public int batchSize = 3;

    [Min(0f), Tooltip("Seconds the mothership takes to fly between spawn platforms.")]
    public float flightTime = 5f;

    [Min(0), Tooltip("Maximum number of active, non-downed aliens allowed at once. Spawning pauses until the count drops below this limit.")]
    public int maxOnScreenEnemies = 10;

}