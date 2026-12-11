using UnityEngine;

/// <summary>
/// Adds distance-driven hops, side-to-side rocking, and a tipped pose to a creature's visual model.
/// Put it on the model-holding child, not the moving root, because it owns that Transform's local position and rotation while tracking the parent.
/// </summary>
public class ToyBob : MonoBehaviour
{
    [Tooltip("Maximum vertical lift of each walking hop, in metres.")]
    public float hopHeight = 0.25f;
    [Tooltip("Hops per metre travelled, so faster units hop faster and a stopped unit stops hopping.")]
    public float hopsPerMetre = 1.2f;
    [Tooltip("Maximum local Z-axis rocking angle during each hop, in degrees.")]
    public float rockDegrees = 10f;
    [Tooltip("How far to raise the model when it lies on its side, about half its width.")]
    public float lyingHeight = 0.3f;

    const float BumpSeconds = 0.2f;
    const float MinFootstepInterval = 0.08f;
    
    [Header("Sound Effects")]
    [Tooltip("Optional sound played on bumps and attack motions; falls back to the default attack sound when empty.")]
    [SerializeField] private SoundObject hopSound;
    [Tooltip("Optional sound played when a walking hop lands; falls back to the creature or scene footstep sound.")]
    [SerializeField] private SoundObject footstepSound;

    Vector3 restPosition;
    Vector3 lastPosition;
    Quaternion restRotation;
    bool hasInitialized;
    Creature creature;
    AudioSource audioSource;
    Transform trackingParent;
    float phase;
    float bumpStart = float.NegativeInfinity;

    // Track hop grounding for footstep audio
    int lastHopIndex;
    bool wasBumping;
    float lastFootstepTime = float.NegativeInfinity;

    // Stores the randomly chosen tip angle once the creature goes down
    float fallRollAngle = 0f;
    bool wasDown;

    public Vector3 RestPosition => hasInitialized ? restPosition : transform.localPosition;
    public Quaternion RestRotation => hasInitialized ? restRotation : transform.localRotation;

    void Awake()
    {
        restPosition = transform.localPosition;
        restRotation = transform.localRotation;
        hasInitialized = true;

        // Fall back to self if there is no parent, although child is recommended
        trackingParent = transform.parent != null ? transform.parent : transform;
        lastPosition = trackingParent.position;

        creature = GetComponentInParent<Creature>();

        if (transform.parent == null)
        {
            Debug.LogWarning($"[ToyBob] On root GameObject '{gameObject.name}'. Re-parent this to a child holding visual mesh to ensure movement doesn't overwrite local adjustments!", this);
        }
        
        audioSource = creature.CreatureSfxSource;
    }

    // One hop in place, for an attack or a chop.
    public void Bump(SoundObject sound = null)
    {
        bumpStart = Time.time;
        wasBumping = true;
        if (SoundManager.Instance != null)
        {
            SoundObject soundToPlay = sound != null
                ? sound
                : (hopSound != null ? hopSound : SoundManager.Instance.DefaultAttackSound);
            SoundManager.Instance.PlaySFX(soundToPlay, audioSource);
        }
    }

    void OnEnable()
    {
        wasDown = false;
        wasBumping = false;
        phase = 0f;
        lastHopIndex = 0;
    }
    
    private static readonly System.Random rng = new System.Random();
    void LateUpdate()
    {
        if (creature != null && creature.Down)
        {
            // Pick +90° or -90° on the local Z-axis on the single frame it drops
            if (!wasDown)
            {
                wasDown = true;
                fallRollAngle = (rng.Next(0, 2) == 0) ? 90f : -90f;
            }

            phase = 0f;
            lastHopIndex = 0;
            wasBumping = false;

            // Elevate position so model doesn't clip below ground
            transform.localPosition = restPosition + Vector3.up * lyingHeight;

            // Apply the chosen 90-degree roll along the local Z-axis
            Quaternion tippedRotation = restRotation * Quaternion.Euler(0f, 0f, fallRollAngle);

            transform.localRotation = Quaternion.RotateTowards(
                transform.localRotation,
                tippedRotation,
                360f * Time.deltaTime
            );
            return;
        }

        // Reset if revived
        wasDown = false;

        // While airborne, suppress ground walking hops (CreatureFlight handles hover bobbing)
        if (creature != null && creature.IsAirborne)
        {
            lastPosition = trackingParent.position;
            phase = 0f;
            lastHopIndex = 0;

            float airborneBump = 0f;
            float sinceAirBump = Time.time - bumpStart;
            if (sinceAirBump < BumpSeconds)
                airborneBump = Mathf.Sin((sinceAirBump / BumpSeconds) * Mathf.PI) * hopHeight;

            wasBumping = false;

            transform.localPosition = Vector3.Lerp(transform.localPosition, restPosition + Vector3.up * airborneBump, 12f * Time.deltaTime);
            transform.localRotation = Quaternion.Slerp(transform.localRotation, restRotation, 12f * Time.deltaTime);
            return;
        }

        Vector3 moved = trackingParent.position - lastPosition;
        moved.y = 0f;
        lastPosition = trackingParent.position;

        bool isMoving = moved.sqrMagnitude > 1e-5f;

        // Calculate phase change based on speed
        if (isMoving)
        {
            phase += moved.magnitude * hopsPerMetre * Mathf.PI;
        }
        else if (phase > 0.001f)
        {
            // If stopped, smoothly bring visual to ground instead of stopping mid-hop
            float targetPhase = Mathf.Ceil(phase / Mathf.PI) * Mathf.PI;
            phase = Mathf.MoveTowards(phase, targetPhase, 4f * Mathf.PI * Time.deltaTime);
        }

        // Detect when a hop cycle completes (phase crosses PI or 2*PI)
        int rawHopIndex = Mathf.FloorToInt(phase / Mathf.PI);
        bool touchedDownFromWalk = rawHopIndex > lastHopIndex;

        phase = Mathf.Repeat(phase, 2f * Mathf.PI);
        lastHopIndex = Mathf.FloorToInt(phase / Mathf.PI);

        // Calculate lift/bounce values
        float wave = Mathf.Sin(phase);
        float lift = Mathf.Abs(wave) * hopHeight;
        float sinceBump = Time.time - bumpStart;
        bool isBumping = sinceBump < BumpSeconds;

        if (isBumping)
        {
            lift = Mathf.Max(lift, Mathf.Sin((sinceBump / BumpSeconds) * Mathf.PI) * hopHeight);
        }

        // Trigger footstep when landing from a walk hop or when a bump finishes
        bool touchedDownFromBump = wasBumping && !isBumping;
        if ((touchedDownFromWalk && !isBumping) || touchedDownFromBump)
        {
            PlayFootstep();
        }
        wasBumping = isBumping;

        transform.localPosition = restPosition + Vector3.up * lift;

        // Apply local side-to-side rocking by modifying only the local Z-axis (roll/tilt)
        transform.localRotation = restRotation * Quaternion.Euler(0f, 0f, wave * rockDegrees);
    }

    void PlayFootstep()
    {
        if (Time.time - lastFootstepTime < MinFootstepInterval)
            return;

        if (SoundManager.Instance == null)
            return;

        SoundObject soundToPlay = footstepSound != null
            ? footstepSound
            : (creature != null ? creature.FootstepSound : SoundManager.Instance.DefaultFootstepSound);

        if (soundToPlay != null)
        {
            AudioSource source = audioSource != null
                ? audioSource
                : (creature != null ? creature.CreatureSfxSource : null);

            lastFootstepTime = Time.time;
            SoundManager.Instance.PlaySFX(soundToPlay, source);
        }
    }

    public void ResetPose()
    {
        transform.localPosition = RestPosition;
        transform.localRotation = RestRotation;
    }
}