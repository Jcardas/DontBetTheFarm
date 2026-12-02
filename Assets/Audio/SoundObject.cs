using UnityEngine;

[CreateAssetMenu(fileName = "NewSoundData", menuName = "Audio/Sound Object")]
public class SoundObject : ScriptableObject
{
    [Tooltip("Add multiple clips to automatically pick one at random each time it plays.")]
    public AudioClip[] clips;

    [Range(0f, 2f)]
    public float volume = 1.0f;

    [Range(0.1f, 3f)]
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