using UnityEngine;


[System.Serializable]
public class SpecialWaveEnemy
{
    public GameObject enemyPrefab;
    public int number = 1;
}

[System.Serializable]
public class BasicWaveEnemy
{
    public GameObject enemyPrefab;
    public int weight = 1;
}

[System.Serializable]
public class WaveMutation
{
    public MutationData mutation;
    public int weight = 1;
}

[System.Serializable]
public class Wave
{
    // Wave Name
    public string waveName;

    public SpecialWaveEnemy[] specialEnemyPool;
    public WaveMutation[] mutationPool;
    [Min(0)] public int difficultyRating = 1;

    // Kept hidden so existing sandbox scene data still deserializes; runtime spawning uses mutationPool.
    [HideInInspector] public BasicWaveEnemy[] enemyPool;

    // Enemies Spawning Levers
    public float spawnDelay = 0.5f;         // Delay between spawning each enemy in a batch
    public int batchSize = 3;               // Number of enemies that spawn at a platform before the Mothership moves on to the next platform
    public float flightTime = 5f;           // Time it takes for the Mothership to move from one platform to the next
    public int maxOnScreenEnemies = 10;     // Maximum number of enemies allowed on screen at once

}