using System;
using UnityEngine;
using UnityEngine.AI;

// The farmer's only weapon: a double-barrel that sprays pellets toward a point, in a level fan plus a raised row that can
// reach fliers and hovering UFOs. He fires it on his own at enemies inside his attack range (Farmer.PerformAttack),
// and Space (PlayerControls) fires it toward the cursor out to the full range. Two shells, then a reload, shared by both.
// It works whether or not he is selected, but a knocked-out farmer can't fire.
[RequireComponent(typeof(Creature))]
public class Shotgun : MonoBehaviour
{
    const int MaxShells = 2;
    const float ChestHeight = 0.6f;

    enum State { Ready, Reloading }

    [Tooltip("Pellets in the level fan, spread evenly across the cone.")]
    public int pellets = 7;
    [Tooltip("Width of the pellet fan, in degrees.")]
    public float coneDegrees = 30f;
    [Tooltip("Extra pellets angled upward, spread across the same cone, so a shot can hit flying enemies and UFOs.")]
    public int raisedPellets = 3;
    [Tooltip("How far the raised pellets angle up, in degrees.")]
    public float raisedDegrees = 15f;
    [Tooltip("How far a pellet flies, from the muzzle.")]
    public float range = 12f;
    [Tooltip("Damage each pellet does to the first enemy it hits.")]
    public int pelletDamage = 5;
    [Tooltip("Seconds from one shot until the next is allowed, while shells are left.")]
    public float shotCooldown = 0.3f;
    [Tooltip("Seconds to reload both shells once they are spent.")]
    public float reloadSeconds = 2f;
    [Tooltip("Barrel tip the pellets fly from. Chest height in front of him if empty.")]
    public Transform muzzle;
    [Tooltip("How long each pellet's streak stays on screen.")]
    public float tracerSeconds = 0.06f;
    [Tooltip("Material for the pellet streaks.")]
    public Material tracer;
    [Tooltip("AudioSource on the farmer that plays the shot sound.")]
    public AudioSource audioSource;
    [Tooltip("Played on every shot that fires.")]
    public SoundObject shot;
    [Tooltip("Where the reload ring floats while he reloads: metres to the right of him on screen, and up.")]
    public Vector2 reloadRingOffset = new Vector2(0.9f, 1.3f);
    public Color reloadTint = new Color(1f, 0.75f, 0.2f);

    Creature self;
    ToyBob toy;
    State state;
    int shells = MaxShells;
    float nextShot, reloadedAt;
    ProgressRing reloadRing;

    public int Shells => shells;
    public bool Reloading => state == State.Reloading;
    public float ReloadProgress => Reloading ? Mathf.Clamp01(1f - (reloadedAt - Time.time) / reloadSeconds) : 1f;

    void Awake()
    {
        self = GetComponent<Creature>();
        toy = GetComponentInChildren<ToyBob>();
    }

    // The reload shows on a copy of his work ring beside him, so the cursor stays free for orders.
    void Start()
    {
        var work = GetComponent<ProgressRing>();
        if (work == null || work.fill == null) return;
        var holder = new GameObject("ReloadRing");
        holder.SetActive(false); // the copy's Awake waits until its fill is set
        holder.transform.SetParent(transform, false);
        var view = Instantiate(work.fill.transform.parent.gameObject, holder.transform);
        reloadRing = holder.AddComponent<ProgressRing>();
        reloadRing.fill = view.transform.Find(work.fill.name).GetComponent<UnityEngine.UI.Image>();
        holder.SetActive(true);
    }

    void Update()
    {
        if (reloadRing && Reloading && !self.Down)
        {
            reloadRing.Set(ReloadProgress, reloadTint);
            if (Camera.main) reloadRing.fill.transform.parent.position = transform.position
                + Camera.main.transform.right * reloadRingOffset.x + Vector3.up * reloadRingOffset.y;
        }

        if (state != State.Reloading || Time.time < reloadedAt) return;
        shells = MaxShells;
        state = State.Ready;
    }

    public void Fire(Vector3 aimPoint)
    {
        if (self.Down || state == State.Reloading || Time.time < nextShot) return;

        Vector3 aim = aimPoint - transform.position;
        aim.y = 0f;
        if (aim.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(aim);
        Vector3 from = muzzle ? muzzle.position : transform.position + Vector3.up * ChestHeight;

        Vector3 toAim = aimPoint - from;
        Vector3 flatToAim = new Vector3(toAim.x, 0f, toAim.z);
        Vector3 forward = flatToAim.sqrMagnitude > 0.25f && Vector3.Dot(flatToAim, transform.forward) > 0f
            ? flatToAim.normalized
            : transform.forward;

        // If aiming at an airborne target (flying creature or UFO), pitch the main fan directly at its elevation
        float targetPitch = 0f;
        if (toAim.y > 0.4f && flatToAim.sqrMagnitude > 0.01f)
        {
            targetPitch = Mathf.Clamp(Mathf.Atan2(toAim.y, flatToAim.magnitude) * Mathf.Rad2Deg, 0f, 70f);
        }

        Spray(from, forward, pellets, targetPitch);
        Spray(from, forward, raisedPellets, Mathf.Clamp(targetPitch + raisedDegrees, raisedDegrees, 75f));

        if (toy) toy.Bump(SoundManager.Instance != null ? SoundManager.Instance.DefaultAttackSound : null);
        if (shot) SoundManager.Instance?.PlaySFX(shot, audioSource);
        nextShot = Time.time + shotCooldown;
        if (--shells > 0) return;
        state = State.Reloading;
        reloadedAt = Time.time + reloadSeconds;
    }

    // One row of `count` pellets across the cone around `forward`, tilted `upDegrees` above level.
    void Spray(Vector3 from, Vector3 forward, int count, float upDegrees)
    {
        Vector3 tilted = Quaternion.AngleAxis(-upDegrees, Vector3.Cross(Vector3.up, forward)) * forward;
        for (int i = 0; i < count; i++)
        {
            float angle = count == 1 ? 0f : Mathf.Lerp(-coneDegrees / 2f, coneDegrees / 2f, i / (count - 1f));
            Vector3 direction = Quaternion.AngleAxis(angle, Vector3.up) * tilted;
            Streak(from, Pellet(from, direction));
        }
    }

    // Flies through the farmer, his own animals and anyone already down; the first standing enemy (or enemy UFO)
    // takes the hit, and anything else solid (tree, barn, any building) stops the pellet. Returns where it ended.
    Vector3 Pellet(Vector3 from, Vector3 direction)
    {
        var hits = Physics.RaycastAll(from, direction, range, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (var hit in hits)
        {
            if (hit.collider.transform.IsChildOf(transform)) continue;

            var ufo = hit.collider.GetComponentInParent<UFO>();
            if (ufo != null && ufo.CanBeShotDown && !ufo.Down)
            {
                ufo.TakeDamage(pelletDamage);
                return hit.point;
            }

            var target = hit.collider.GetComponentInParent<Creature>();
            if (target == null) return hit.point;
            if (target.Team == self.Team || target.Down)
            {
                if (hit.collider.GetComponentInParent<NavMeshAgent>()) continue; // a unit, not a building
                return hit.point;
            }
            target.TakeDamage(pelletDamage);
            return hit.point;
        }
        return from + direction * range;
    }

    void Streak(Vector3 from, Vector3 to)
    {
        var line = new GameObject("Pellet").AddComponent<LineRenderer>();
        line.SetPositions(new[] { from, to });
        line.widthMultiplier = 0.04f;
        line.sharedMaterial = tracer;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Destroy(line.gameObject, tracerSeconds);
    }
}