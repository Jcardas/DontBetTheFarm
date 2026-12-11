using UnityEditor;
using UnityEngine;

/// <summary>
/// Provides a wave-balancing Inspector for WaveManager, including nested spawn and mutation-pool data.
/// It edits the same serialized wave assets consumed by WaveManager during night spawning.
/// </summary>
[CustomEditor(typeof(WaveManager))]
public class WaveManagerEditor : Editor
{
    private SerializedProperty waves;
    private SerializedProperty motherships;
    private SerializedProperty baseAlienPrefab;

    private void OnEnable()
    {
        waves = serializedObject.FindProperty("waves");
        motherships = serializedObject.FindProperty("motherships");
        baseAlienPrefab = serializedObject.FindProperty("baseAlienPrefab");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        EditorGUILayout.LabelField("Alien Wave Balancing", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Each night uses the next wave entry. Standard aliens use the mutation pool and difficulty cap; special enemies are scheduled across the night.",
            MessageType.Info);

        EditorGUILayout.PropertyField(
            baseAlienPrefab,
            new GUIContent("Standard Alien Prefab", "Base creature used for regular wave spawns before wave mutations are applied."));
        EditorGUILayout.PropertyField(
            motherships,
            new GUIContent("Motherships", "Ships that spawn this wave from their active spawn platforms."),
            true);

        DrawWaves();
        serializedObject.ApplyModifiedProperties();
    }

    private void DrawWaves()
    {
        EditorGUILayout.Space();
        EditorGUILayout.LabelField(
            new GUIContent("Wave List", "Waves are played in order and repeat from the first entry after the last."),
            EditorStyles.boldLabel);

        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField($"Configured Waves: {waves.arraySize}");
        if (GUILayout.Button("Add Wave", GUILayout.Width(90)))
        {
            int index = waves.arraySize;
            waves.InsertArrayElementAtIndex(index);
            SerializedProperty added = waves.GetArrayElementAtIndex(index);
            added.FindPropertyRelative("waveName").stringValue = $"Wave {index + 1}";
            added.FindPropertyRelative("specialEnemyPool").arraySize = 0;
            added.FindPropertyRelative("mutationPool").arraySize = 0;
            added.FindPropertyRelative("difficultyRating").intValue = 1;
            added.FindPropertyRelative("spawnDelay").floatValue = 0.5f;
            added.FindPropertyRelative("batchSize").intValue = 3;
            added.FindPropertyRelative("flightTime").floatValue = 5f;
            added.FindPropertyRelative("maxOnScreenEnemies").intValue = 10;
            added.isExpanded = true;
        }
        EditorGUILayout.EndHorizontal();

        for (int i = 0; i < waves.arraySize; i++)
            DrawWave(waves.GetArrayElementAtIndex(i), i);
    }

    private void DrawWave(SerializedProperty wave, int index)
    {
        SerializedProperty waveName = wave.FindPropertyRelative("waveName");
        string title = string.IsNullOrWhiteSpace(waveName.stringValue)
            ? $"Wave {index + 1}"
            : $"{index + 1}. {waveName.stringValue}";

        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.BeginHorizontal();
        wave.isExpanded = EditorGUILayout.Foldout(wave.isExpanded, title, true, EditorStyles.foldoutHeader);
        if (GUILayout.Button("Remove", GUILayout.Width(70)))
        {
            waves.DeleteArrayElementAtIndex(index);
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
            return;
        }
        EditorGUILayout.EndHorizontal();

        if (wave.isExpanded)
        {
            EditorGUI.indentLevel++;
            EditorGUILayout.PropertyField(waveName, new GUIContent("Wave Name", "Editor-facing name used to identify this wave."));
            EditorGUILayout.PropertyField(
                wave.FindPropertyRelative("difficultyRating"),
                new GUIContent("Difficulty Cap", "Random target difficulty is selected from the standard alien's base rating up to this cap. Mutation ratings count toward the target."));

            SerializedProperty mutationPool = wave.FindPropertyRelative("mutationPool");
            DrawArraySection(
                mutationPool,
                "Standard Alien Mutation Pool",
                "Mutations available to regular aliens. Each eligible mutation is selected by relative weight, limited by the difficulty cap and unused mutation slots.");
            EditorGUILayout.HelpBox(
                $"Configured mutation entries: {mutationPool.arraySize}; combined selection weight: {GetTotalWeight(mutationPool)}. Higher weights make an eligible mutation more likely, not more difficult.",
                MessageType.None);

            SerializedProperty specialPool = wave.FindPropertyRelative("specialEnemyPool");
            DrawArraySection(
                specialPool,
                "Special Enemies",
                "Special enemy prefabs are shuffled and scheduled at randomized points throughout the night.");
            EditorGUILayout.HelpBox(
                $"Scheduled special enemies this night: {GetSpecialEnemyCount(specialPool)}.",
                MessageType.None);

            EditorGUILayout.LabelField("Spawn Pacing", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(
                wave.FindPropertyRelative("spawnDelay"),
                new GUIContent("Delay Between Spawns", "Seconds between standard aliens spawned in one batch."));
            EditorGUILayout.PropertyField(
                wave.FindPropertyRelative("batchSize"),
                new GUIContent("Batch Size", "Standard aliens spawned at each active platform visit."));
            EditorGUILayout.PropertyField(
                wave.FindPropertyRelative("flightTime"),
                new GUIContent("Platform Flight Time", "Seconds for the mothership to fly between spawn platforms."));
            EditorGUILayout.PropertyField(
                wave.FindPropertyRelative("maxOnScreenEnemies"),
                new GUIContent("Maximum Active Enemies", "Spawning pauses while the number of active, non-downed aliens reaches this limit."));
            EditorGUI.indentLevel--;
        }

        EditorGUILayout.EndVertical();
    }

    private static void DrawArraySection(SerializedProperty property, string label, string tooltip)
    {
        EditorGUILayout.PropertyField(property, new GUIContent(label, tooltip), true);
    }

    private static int GetTotalWeight(SerializedProperty mutationPool)
    {
        int total = 0;
        for (int i = 0; i < mutationPool.arraySize; i++)
        {
            SerializedProperty entry = mutationPool.GetArrayElementAtIndex(i);
            SerializedProperty weight = entry.FindPropertyRelative("weight");
            if (weight != null)
                total += Mathf.Max(0, weight.intValue);
        }
        return total;
    }

    private static int GetSpecialEnemyCount(SerializedProperty specialPool)
    {
        int total = 0;
        for (int i = 0; i < specialPool.arraySize; i++)
        {
            SerializedProperty entry = specialPool.GetArrayElementAtIndex(i);
            SerializedProperty number = entry.FindPropertyRelative("number");
            if (number != null)
                total += Mathf.Max(0, number.intValue);
        }
        return total;
    }
}
