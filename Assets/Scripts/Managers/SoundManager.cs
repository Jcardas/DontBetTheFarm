using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering;
using UnityEngine.Serialization;

public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance { get; private set; }
    
    [SerializeField] private AudioMixer mainAudioMixer;

    [FormerlySerializedAs("sfxSource")] [SerializeField] private AudioSource mainSfxSource;
    [FormerlySerializedAs("musicSource")] [SerializeField] private AudioSource mainMusicSource;

    [SerializeField] private float musicVolume = 0.50f;
    [SerializeField] private float sfxVolume = 0.50f;
    
    
    [Header("Default Sound Effects")]
    [SerializeField] private SoundObject defaultFootstepSound;
    [SerializeField] private SoundObject defaultAttackSound;
    [SerializeField] private SoundObject defaultInteractSound;
    
    public SoundObject DefaultFootstepSound => defaultFootstepSound;
    public SoundObject DefaultAttackSound => defaultAttackSound;
    public SoundObject DefaultInteractSound => defaultInteractSound;
    
    private void Awake()
    {
        if(Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

    }

    public void PlayMusic(SoundObject musicObject, bool loop = true)
    {
        if (musicObject == null) return;

        AudioClip clip = musicObject.GetClip();
        if (clip == null)
        {
            Debug.LogWarning($"SoundData '{musicObject.name}' has no AudioClips assigned!");
            return;
        }

        mainMusicSource.loop = loop;
        mainMusicSource.clip = clip;
        mainMusicSource.volume = musicObject.volume;
        mainMusicSource.pitch = musicObject.pitch;
        mainMusicSource.Play();
    }

    /// <summary>
    /// Plays a sound effect from the provided SoundData. If no AudioSource is provided, it will use the main SFX source.
    /// </summary>
    /// <param name="sfxObject">The SoundData to play.</param>
    /// <param name="audioSource">The AudioSource to play the sound on. If null, the main SFX source will be used. (General Stereo)</param>
    public void PlaySFX(SoundObject sfxObject, AudioSource audioSource = null)
    { 
        if (sfxObject == null) return;
        
        AudioClip clip = sfxObject.GetClip();
        if (clip == null)
        {
            Debug.LogWarning($"SoundData '{sfxObject.name}' has no AudioClips assigned!");
            return;
        }
        
        // If no audio source is provided, use the main SFX source
        if (audioSource == null)
        {
            audioSource = mainSfxSource;
        }

        audioSource.pitch = sfxObject.GetPitch();
        audioSource.PlayOneShot(clip, sfxObject.volume);
    }

    public void SetMasterVolume(float sliderValue) => SetMixerVolume("MasterVolume", sliderValue);
    public void SetMusicVolume(float sliderValue) => SetMixerVolume("MusicVolume", sliderValue);
    public void SetSFXVolume(float sliderValue) => SetMixerVolume("SFXVolume", sliderValue);
    
    private void SetMixerVolume(string parameterName, float sliderValue)
    {
        // Convert the slider value (0 to 1) to a decibel value for the AudioMixer
        float dB;
        if (sliderValue <= 0.0001f)
            dB = -80f; // Minimum volume in dB
        else
            dB = Mathf.Log10(sliderValue) * 20f; // Convert linear volume to dB

        mainAudioMixer.SetFloat(parameterName, dB);
    }
}
