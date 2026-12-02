using UnityEngine;

// Makes a unit hop along like a toy being walked across a table, rocking side to side each hop,
// and tip onto its side when knocked out. Works for anything that moves, NavMeshAgent or not.
// Put it on the child that holds the model, not on the object that moves: it owns this transform's
// local position and rotation.
public class ToyBob : MonoBehaviour
{
    public float hopHeight = 0.25f;
    [Tooltip("Hops per metre travelled, so faster units hop faster and a stopped unit stops hopping.")]
    public float hopsPerMetre = 1.2f;
    public float rockDegrees = 10f;
    [Tooltip("How far to raise the model when it lies on its side, about half its width.")]
    public float lyingHeight = 0.3f;

    const float BumpSeconds = 0.2f;
    
    [Header("Sound Effects")]
    [SerializeField] private SoundObject hopSound;

    Vector3 restPosition;
    Vector3 lastPosition;
    Quaternion restRotation;
    bool hasInitialized;
    Creature creature;
    Transform trackingParent;
    float phase;
    float bumpStart = float.NegativeInfinity;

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
    }

    // One hop in place, for an attack or a chop.
    public void Bump()
    {
        bumpStart = Time.time;
        SoundManager.Instance.PlaySFX(hopSound);
    }

    void OnEnable()
    {
        wasDown = false;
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

            float airborneBump = 0f;
            float sinceAirBump = Time.time - bumpStart;
            if (sinceAirBump < BumpSeconds)
                airborneBump = Mathf.Sin((sinceAirBump / BumpSeconds) * Mathf.PI) * hopHeight;

            transform.localPosition = Vector3.Lerp(transform.localPosition, restPosition + Vector3.up * airborneBump, 12f * Time.deltaTime);
            transform.localRotation = Quaternion.Slerp(transform.localRotation, restRotation, 12f * Time.deltaTime);
            return;
        }

        Vector3 moved = trackingParent.position - lastPosition;
        moved.y = 0f;
        lastPosition = trackingParent.position;

        // Calculate phase change based on speed
        if (moved.sqrMagnitude > 1e-8f)
        {
            phase += moved.magnitude * hopsPerMetre * Mathf.PI;
        }
        else
        {
            // If stopped, smoothly bring visual to ground instead of stopping mid-hop
            phase = Mathf.MoveTowards(phase, Mathf.Ceil(phase / Mathf.PI) * Mathf.PI, 4f * Mathf.PI * Time.deltaTime);
        }

        phase = Mathf.Repeat(phase, 2f * Mathf.PI);

        // Calculate lift/bounce values
        float wave = Mathf.Sin(phase);
        float lift = Mathf.Abs(wave) * hopHeight;
        float sinceBump = Time.time - bumpStart;

        if (sinceBump < BumpSeconds)
        {
            lift = Mathf.Max(lift, Mathf.Sin((sinceBump / BumpSeconds) * Mathf.PI) * hopHeight);
        }

        transform.localPosition = restPosition + Vector3.up * lift;

        // Apply local side-to-side rocking by modifying only the local Z-axis (roll/tilt)
        transform.localRotation = restRotation * Quaternion.Euler(0f, 0f, wave * rockDegrees);
    }

    public void ResetPose()
    {
        transform.localPosition = RestPosition;
        transform.localRotation = RestRotation;
    }
}