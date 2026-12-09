using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TimeManager : MonoBehaviour
{
    public static TimeManager Instance { get; private set; }

    public const int CIRCLE_DEGREES = 360;  // 360 degrees in a circle
    public const int HOURS_IN_DAY = 12;     // 12 hours of day
    public const int HOURS_IN_NIGHT = 12;   // 12 hours of night
    public const int DAY_START_TIME = 6;    // 6am
    public const int NIGHT_START_TIME = 18; // 6pm
    public const int DAY_LENGTH = HOURS_IN_DAY + HOURS_IN_NIGHT;
    private const float NightTimeSpeedMultiplier = 2f;
    public float NightDurationSeconds => lengthOfHour * HOURS_IN_NIGHT / NightTimeSpeedMultiplier;

    public bool timePaused =    false;      // Is time paused?
    public int currentDay =     1;          // Current day count
    public float lengthOfHour = 10f;        // Length of time an hour takes in seconds
    public float currentTime =   0f;
    public float timePassed =    0f;        // Total time passed in seconds
    public float starEmissionRate = 1000f;

    protected bool isDayTimeFlag = false;

    public Transform celestialRig;
    public Light sunLight;
    public Light moonLight;
    public ParticleSystem starSystem;
    
    [Header("Sound Effects")]
    [SerializeField] private SoundObject dayStartSound;
    [SerializeField] private SoundObject nightStartSound;
    [SerializeField] private SoundObject dayMusic;
    [SerializeField] private SoundObject nightMusic;

    [Header("Ambient Sounds")]
    [SerializeField] private List<SoundObject> dayAmbientSounds = new();
    [SerializeField] private List<SoundObject> nightAmbientSounds = new();
    [SerializeField, Min(0f)] private float transitionAmbientDelay = 5f;
    [SerializeField, Min(0.1f)] private float minAmbientInterval = 20f;
    [SerializeField, Min(0.1f)] private float maxAmbientInterval = 45f;
    private float nextAmbientTime;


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

    void Start()
    {
        // On boot up, time starts at 6am on day 1
        currentTime = DAY_START_TIME;
        nextAmbientTime = Time.time + RandomAmbientInterval();
    }

    void Update()
    {
        if (!timePaused)
        {
            PassTime();

            int currentHour = (int)getHour();

            if (currentHour >= DAY_START_TIME && currentHour < NIGHT_START_TIME && !isDayTimeFlag)
            {
                setDayTime();
            }

            if ((currentHour >= NIGHT_START_TIME || currentHour < DAY_START_TIME) && isDayTimeFlag)
            {
                setNightTime();
            }

            UpdateStarSystem();
            UpdateAmbientSounds();
        }
    }

    private bool wasAmbientPlaying;

    private void UpdateAmbientSounds()
    {
        if (SoundManager.Instance == null) return;

        // 1. Wait until the current long ambient track finishes completely
        if (SoundManager.Instance.IsAmbientPlaying)
        {
            wasAmbientPlaying = true;
            return;
        }

        // 2. The track just ended — start the quiet gap timer now
        if (wasAmbientPlaying)
        {
            wasAmbientPlaying = false;
            nextAmbientTime = Time.time + RandomAmbientInterval();
            return;
        }

        // 3. Wait for the gap timer to finish, then start the next track
        if (Time.time < nextAmbientTime) return;

        List<SoundObject> sounds = isDayTimeFlag ? dayAmbientSounds : nightAmbientSounds;
        if (sounds == null || sounds.Count == 0) return;

        SoundObject ambient = sounds[Random.Range(0, sounds.Count)];
        if (ambient != null)
        {
            SoundManager.Instance.PlayEnvironmentAmbient(ambient);
            wasAmbientPlaying = true;
        }
    }

    private void ResetAmbientForTimeChange()
    {
        wasAmbientPlaying = false;
        SoundManager.Instance?.StopEnvironmentAmbient();
        nextAmbientTime = Time.time + transitionAmbientDelay;
    }



    private float RandomAmbientInterval() =>
        Random.Range(Mathf.Min(minAmbientInterval, maxAmbientInterval),
            Mathf.Max(minAmbientInterval, maxAmbientInterval));

    /**
     * Called Every frame to update the time. It calculates the current time and total time passed based on the length of an hour and the delta time since the last frame.
     */
    void PassTime()
    {
        if (celestialRig != null)
        {
            RotateCelestialBodies();
        }

        float timeSpeed = currentTime >= DAY_START_TIME && currentTime < NIGHT_START_TIME
            ? 1f
            : NightTimeSpeedMultiplier;
        currentTime += Time.deltaTime / lengthOfHour * timeSpeed;
        currentTime %= DAY_LENGTH; // Wrap around to 0 after 24 hours

        timePassed += Time.deltaTime;
    }

    void RotateCelestialBodies()
    {
        float rotationX = getClockDegrees() - (CIRCLE_DEGREES / 2);
        celestialRig.rotation = Quaternion.Euler(rotationX, -45f, 0f);
    }

    void setDayTime()
    {
        currentDay++;
        Debug.Log("Day " + currentDay + " has started.");

        ResetAmbientForTimeChange();
        SoundManager.Instance.PlaySFX(dayStartSound);
        SoundManager.Instance.PlayMusic(dayMusic);

        isDayTimeFlag = true;
        NightLightOff();
        DayLightOn();

        WaveManager.Instance.RetreatWave();
        WaveManager.Instance.CloakMotherships();
    }

    void setNightTime()
    {
        Debug.Log("Night has started.");

        ResetAmbientForTimeChange();
        SoundManager.Instance.PlaySFX(nightStartSound);
        SoundManager.Instance.PlayMusic(nightMusic);

        isDayTimeFlag = false;
        DayLightOff();
        NightLightOn();
    
        WaveManager.Instance.UncloakMotherships();
        WaveManager.Instance.SpawnWave(currentDay);
    }


    void DayLightOn()
    {
        if (sunLight != null)
        {
            sunLight.intensity = 1f;
            sunLight.shadows = LightShadows.Soft;
            sunLight.shadowStrength = 1f;
        }
    }

    void DayLightOff()
    {
        if (sunLight != null)
        {
            sunLight.intensity = 0f;
            sunLight.shadows = LightShadows.None;
            sunLight.shadowStrength = 0f;
        }
    }

    void NightLightOn()
    {
        if (moonLight != null)
        {
            moonLight.intensity = 1f;
            moonLight.shadows = LightShadows.Soft;
            moonLight.shadowStrength = 1f;
        }
    }

    void NightLightOff()
    {
        if (moonLight != null)
        {
            moonLight.intensity = 0f;
            moonLight.shadows = LightShadows.None;
            moonLight.shadowStrength = 0f;
        }
    }

    void UpdateStarSystem()
    { 
        if (starSystem != null)
        {
            var emission = starSystem.emission;
            float currentEmission = emission.rateOverTime.constant;
            float targetEmission = isDayTimeFlag ? 0f : starEmissionRate;

            // Lerp gradually moves the current emission toward the target emission
            emission.rateOverTime = Mathf.Lerp(currentEmission, targetEmission, Time.deltaTime * 0.5f);
        }
    }

    // ACCESSORS AND MUTATORS
    public float getHour()
    {
        return currentTime;
    }

    public int getDay()
    {
        return currentDay;
    }

    public float getClockDegrees()
    {
        return (getHour() / DAY_LENGTH) * CIRCLE_DEGREES;
    }
    
    // Returns true if it is currently daytime, false if it is nighttime
    public bool IsDayTime()
    {
        return isDayTimeFlag;
    }

    public void ForceNight()
    {
        currentTime = NIGHT_START_TIME;
        setNightTime();
    }

    public void ForceDay()
    {
        currentTime = DAY_START_TIME;
        setDayTime();
    }
}
