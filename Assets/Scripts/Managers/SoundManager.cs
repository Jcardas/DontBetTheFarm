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
    [SerializeField] private AudioSource ambientSource;

    [SerializeField] private float musicVolume = 0.50f;
    [SerializeField] private float sfxVolume = 0.50f;
    [SerializeField] private float ambientVolume = 0.50f;
    private float uiVolume = 1f;
    
    [Header("Default Sound Effects")]
    [SerializeField] private SoundObject defaultFootstepSound;
    [SerializeField] private SoundObject defaultAttackSound;
    [SerializeField] private SoundObject defaultInteractSound;
    [SerializeField] private SoundObject defaultSelectedSound;
    [SerializeField] private SoundObject defaultBeamDownSound;
    [SerializeField] private SoundObject defaultBeamUpSound;
    [SerializeField] private SoundObject chopWoodSound;
    [SerializeField] private SoundObject llamaSpitSound;
    [SerializeField] private SoundObject uiInvalidSound;
    [SerializeField] private SoundObject technologySound;
    [SerializeField] private SoundObject newMutationSound;
    
    public SoundObject DefaultFootstepSound => defaultFootstepSound;
    public SoundObject DefaultAttackSound => defaultAttackSound;
    public SoundObject DefaultInteractSound => defaultInteractSound;
    public SoundObject DefaultSelectedSound => defaultSelectedSound;
    public SoundObject DefaultBeamDownSound => defaultBeamDownSound;
    public SoundObject DefaultBeamUpSound => defaultBeamUpSound;
    public SoundObject ChopWoodSound => chopWoodSound;
    public SoundObject LlamaSpitSound => llamaSpitSound;
    
    [Header("UI Sound Effects")]
    [SerializeField] private SoundObject defaultUIClickSound;
    [SerializeField] private SoundObject defaultUIHoverSound;
    [SerializeField] private SoundObject defaultUIOpenSound;
    [SerializeField] private SoundObject defaultUICloseSound;
    
    public SoundObject DefaultUIClickSound => defaultUIClickSound;
    public SoundObject DefaultUIHoverSound => defaultUIHoverSound;
    public SoundObject DefaultUIOpenSound => defaultUIOpenSound;
    public SoundObject DefaultUICloseSound => defaultUICloseSound;
    public AudioMixerGroup SFXOutputGroup => mainSfxSource != null ? mainSfxSource.outputAudioMixerGroup : null;
    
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
    
    private void Start()
    {
        SetMusicVolume(musicVolume);
        SetSFXVolume(sfxVolume);
        SetAmbientVolume(ambientVolume);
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
        PlaySFX(sfxObject, audioSource, 1f);
    }

    private void PlaySFX(SoundObject sfxObject, AudioSource audioSource, float volumeScale)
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
        audioSource.PlayOneShot(clip, sfxObject.volume * volumeScale);
    }

    public void SetMasterVolume(float sliderValue) => SetMixerVolume("MasterVolume", sliderValue);
    public void SetMusicVolume(float sliderValue) => SetMixerVolume("MusicVolume", sliderValue);
    public void SetSFXVolume(float sliderValue) => SetMixerVolume("SFXVolume", sliderValue);
    public void SetAmbientVolume(float sliderValue) => SetMixerVolume("AmbientVolume", sliderValue);
    public void SetUIVolume(float sliderValue) => uiVolume = Mathf.Clamp01(sliderValue);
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
    
    // Ambient Sounds Stuff
    
    private float nextGlobalAmbientTime;
    private readonly Dictionary<SoundObject, float> nextPerClipAmbientTime = new();

    
    public bool CanPlayAmbient(SoundObject clip)
    {
        if (clip == null || Time.time < nextGlobalAmbientTime) return false;
        if (nextPerClipAmbientTime.TryGetValue(clip, out float nextTime) && Time.time < nextTime)
            return false;

        return true;
    }

    public void PlayAmbientSFX(SoundObject clip, AudioSource source)
    {
        if (!CanPlayAmbient(clip)) return;

        PlaySFX(clip, source);
        nextGlobalAmbientTime = Time.time + 2.5f;         // At most 1 ambient creature sound every 2.5s globally
        nextPerClipAmbientTime[clip] = Time.time + 6.0f;  // Prevent two cows from mooing back-to-back
    }
    
    // UI Sounds Stuff
    public void PlayUIClick(SoundObject overrideSound = null) => PlayUISFX(overrideSound ?? defaultUIClickSound);
    public void PlayUIHover(SoundObject overrideSound = null) => PlayUISFX(overrideSound ?? defaultUIHoverSound);
    public void PlayUIOpen(SoundObject overrideSound = null) => PlayUISFX(overrideSound ?? defaultUIOpenSound);
    public void PlayUIClose(SoundObject overrideSound = null) => PlayUISFX(overrideSound ?? defaultUICloseSound);
    public void PlayUIInvalid() => PlayUISFX(uiInvalidSound);
    public void PlayUISFX(SoundObject sound) => PlaySFX(sound, null, uiVolume);
    public void PlayTechnology() => PlaySFX(technologySound);
    public void PlayNewMutation() => PlaySFX(newMutationSound);
    
    public bool IsAmbientPlaying => ambientSource != null && ambientSource.isPlaying;

    public void PlayEnvironmentAmbient(SoundObject ambientObject)
    {
        if (ambientObject == null || ambientSource == null) return;

        AudioClip clip = ambientObject.GetClip();
        if (clip == null)
        {
            Debug.LogWarning($"SoundData '{ambientObject.name}' has no AudioClips assigned!");
            return;
        }

        ambientSource.Stop();
        ambientSource.loop = false;
        ambientSource.clip = clip;
        ambientSource.volume = ambientObject.volume;
        ambientSource.pitch = ambientObject.GetPitch();
        ambientSource.Play();
    }

    public void StopEnvironmentAmbient()
    {
        if (ambientSource != null && ambientSource.isPlaying)
            ambientSource.Stop();
    }

    
}
