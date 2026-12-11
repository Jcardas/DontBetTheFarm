using UnityEditor;
using UnityEngine;

/// <summary>
/// Adds an in-Editor preview and stop control to SoundObject assets.
/// It creates a hidden AudioSource for preview playback without changing the asset's saved audio settings.
/// </summary>
[CustomEditor(typeof(SoundObject))]
public class SoundDataEditor : Editor
{
    private AudioSource previewSource;

    // Classic ASCII dance frames
    private static readonly string[] DanceFrames = new string[]
    {
        "(>'-')>",
        "^('-')^",
        "<('-'<)",
        "^('-')^"
    };

    private const string IdleOpen = "('-')";
    private const string IdleBlink = "(-_-)";

    private void OnEnable()
    {
        GameObject previewObj = EditorUtility.CreateGameObjectWithHideFlags(
            "AudioPreview",
            HideFlags.HideAndDontSave,
            typeof(AudioSource)
        );
        previewSource = previewObj.GetComponent<AudioSource>();
    }

    private void OnDisable()
    {
        if (previewSource != null)
        {
            DestroyImmediate(previewSource.gameObject);
        }
    }

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        SoundObject soundData = (SoundObject)target;

        EditorGUILayout.Space(10);
        EditorGUILayout.BeginHorizontal();

        GUI.enabled = soundData.clips != null && soundData.clips.Length > 0;

        if (GUILayout.Button("▶ Preview Sound", GUILayout.Height(30)))
        {
            PlayPreview(soundData);
        }

        if (GUILayout.Button("■ Stop", GUILayout.Height(30), GUILayout.Width(70)))
        {
            previewSource.Stop();
        }

        GUI.enabled = true;

        GUIStyle dancerStyle = new GUIStyle(EditorStyles.boldLabel)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 14
        };

        string displayText;
        double time = EditorApplication.timeSinceStartup;

        if (previewSource != null && previewSource.isPlaying)
        {
            // Dance at ~6 frames per second while playing
            int frameIndex = Mathf.FloorToInt((float)time * 6f) % DanceFrames.Length;
            displayText = $"♪ {DanceFrames[frameIndex]} ♫";
        }
        else
        {
            // Blink for 0.18 seconds every 3 seconds while idle
            double cycle = time % 3.0;
            displayText = (cycle < 0.18) ? IdleBlink : IdleOpen;
        }

        GUILayout.Label(displayText, dancerStyle, GUILayout.Height(30), GUILayout.Width(100));

        EditorGUILayout.EndHorizontal();

        // Keep repainting so he blinks in real time and transitions smoothly into dancing
        Repaint();
    }

    private void PlayPreview(SoundObject soundData)
    {
        AudioClip clip = soundData.GetClip();
        if (clip == null) return;

        previewSource.Stop();
        previewSource.clip = clip;
        previewSource.volume = soundData.volume;
        previewSource.pitch = soundData.GetPitch();
        previewSource.Play();
    }
}