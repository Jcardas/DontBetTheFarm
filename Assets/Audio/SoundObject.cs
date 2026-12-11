using UnityEngine;

/// <summary>
/// Reusable audio asset containing one or more interchangeable clips and playback volume/pitch settings.
/// SoundManager and gameplay components reference these assets for music, creature effects, and UI sounds.
/// </summary>
[CreateAssetMenu(fileName = "NewSoundData", menuName = "Audio/Sound Object")]
public class SoundObject : ScriptableObject
{
    [Tooltip("Add multiple clips to automatically pick one at random each time it plays.")]
    public AudioClip[] clips;

    [Range(0f, 2f)]
    [Tooltip("Playback volume multiplier applied to the selected clip.")]
    public float volume = 1.0f;

    [Range(0.1f, 3f)]
    [Tooltip("Base playback pitch before optional random variation.")]
    public float pitch = 1.0f;

    [Tooltip("Adds random +/- pitch variation (e.g., 0.1 = 0.9 to 1.1). Great for footsteps, chopping, and animal sounds.")]
    [Range(0f, 0.5f)]
    public float pitchVariance = 0f;

    public AudioClip GetClip()
    {
        if (clips == null || clips.Length == 0) return null;
        return clips[Random.Range(0, clips.Length)];
    }

    public float GetPitch()
    {
        if (pitchVariance <= 0f) return pitch;
        return pitch + Random.Range(-pitchVariance, pitchVariance);
    }
}