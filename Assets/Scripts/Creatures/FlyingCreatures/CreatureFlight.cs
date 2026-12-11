using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Handles takeoff, airborne navigation, terrain clearance, landing, and combat swoops for a flying creature.
/// It is added to Creature prefabs with the CanFly capability and coordinates movement with CreatureBrain and NavMeshAgent.
/// </summary>
[RequireComponent(typeof(Creature))]
public class CreatureFlight : MonoBehaviour
{
    public enum FlightState
    {
        Grounded,
        TakingOff,
        Cruising,
        Swooping,
        Landing
    }

    public enum GroundCombatStyle
    {
        [Tooltip("Swoops down to strike and remains low in melee until the target dies or moves far away.")]
        StayLowInCombat,
        [Tooltip("Swoops down to strike, then climbs back up to cruise altitude while waiting for attack cooldown.")]
        SwoopAndClimbBetweenAttacks
    }

    [Header("Altitude & Movement")]
    [Tooltip("Target height above ground while cruising.")]
    [SerializeField] private float cruiseAltitude = 3.2f;
    [Tooltip("Vertical climb speed (m/s).")]
    [SerializeField] private float climbSpeed = 4.5f;
    [Tooltip("Vertical descent speed when landing or swooping (m/s).")]
    [SerializeField] private float descendSpeed = 5.0f;
    [Tooltip("Airborne horizontal speed multiplier over CalculatedMoveSpeed.")]
    [SerializeField] private float airSpeedMultiplier = 1.15f;
    [Tooltip("Turn rate in degrees/sec while airborne.")]
    [SerializeField] private float airTurnSpeed = 360f;
    [Tooltip("Subtle idle hover bob amplitude while airborne.")]
    [SerializeField] private float hoverBobAmplitude = 0.1f;
    [Tooltip("Subtle idle hover bob frequency (cycles/sec).")]
    [SerializeField] private float hoverBobFrequency = 1.6f;

    [Header("Takeoff & Landing")]
    [Tooltip("Minimum horizontal distance to destination before taking off instead of walking.")]
    [SerializeField] private float minTakeoffDistance = 2.2f;
    [Tooltip("Horizontal distance from destination at which the creature begins descending to land.")]
    [SerializeField] private float landingApproachDistance = 2.0f;
    [Tooltip("Forces NavMeshAgent.baseOffset to 0. Off: the flier keeps its agent's offset (how far its pivot sits above its feet), so a creature whose pivot is mid-body, like an alien, doesn't sink into the ground.")]
    [SerializeField] private bool forceZeroBaseOffset = false;
    [Tooltip("Layers considered solid ground for altitude raycasts.")]
    [SerializeField] private LayerMask groundMask = ~0;

    [Header("Ground Attack Swoop")]
    [Tooltip("Flight pattern used when a melee flier attacks ground targets.")]
    [SerializeField] private GroundCombatStyle groundCombatStyle = GroundCombatStyle.SwoopAndClimbBetweenAttacks;
    [Tooltip("Height above ground when swooping down to attack a ground target.")]
    [SerializeField] private float swoopAttackHeight = 0.15f;
    [Tooltip("Horizontal distance from a ground target at which the flier begins its dive.")]
    [SerializeField] private float swoopTriggerDistance = 3.5f;
    [Tooltip("After a strike, how far the flier keeps flying forward while it climbs back up, before it turns around for the next swoop.")]
    [SerializeField] private float swoopPassDistance = 5f;
    [Tooltip("Turn rate in degrees/sec on a swoop run, so the flier turns around in an arc instead of spinning in place.")]
    [SerializeField] private float swoopTurnSpeed = 220f;

    [Header("Terrain Following")]
    [Tooltip("Seconds to ease up or down when the ground below changes height (a cliff, a slope, a rock), instead of snapping to it.")]
    [SerializeField] private float terrainSmoothTime = 0.4f;
    [Tooltip("Shortest distance ahead to look for rising ground, so the flier starts climbing before it gets there. A fast flier looks further.")]
    [SerializeField] private float terrainLookAhead = 2f;

    private Creature creature;
    private NavMeshAgent agent;
    private float savedBaseOffset;

    private FlightState state = FlightState.Grounded;
    private Vector3 flightDestination;
    private Vector3 resolvedLandingPoint;
    private bool hasFlightDestination;
    private bool wantLandAtDestination;
    private float currentHeightAboveGround;
    private float hoverPhase;
    // While fighting another flyer, the height to hold (its own height). Below zero: cruise altitude.
    private float airFightAltitude = -1f;
    private const float MinAirFightAltitude = 1f;
    private float HoldAltitude => airFightAltitude >= 0f ? airFightAltitude : cruiseAltitude;
    // A melee flier's swoop run at a ground target: it flies the way it faces, dives at the target, strikes at the
    // bottom, flies on past while it climbs (passing), then turns around in an arc and dives again.
    private bool swoopRun;
    private bool passing;
    private Vector3 passStart;
    private Vector3 diveTarget;
    private Collider diveBody;
    private bool diveAtBuilding;
    private float diveBottomGap;
    private float lastCooldownSeen;
    // The ground height the flier holds its altitude over, eased so a cliff or a rock doesn't make it jump,
    // and the real ground right underneath, which its feet never go below.
    private float groundRef;
    private float groundRefVelocity;
    private float groundBelow;
    private Vector3 moveDir;
    // How far the pivot sits above the feet (the agent's base offset, which scales with the creature): an alien's pivot is mid-body.
    private float PivotHeight => agent != null ? savedBaseOffset * transform.lossyScale.y : 0f;

    public FlightState State => state;
    public bool CanFly => creature != null && !creature.Down && creature.HasCapability(CreatureCapabilities.CanFly);
    public bool IsAirborne => state != FlightState.Grounded;
    public float CurrentAltitude => currentHeightAboveGround;
    public float CruiseAltitude => cruiseAltitude;
    public bool HasDestination => hasFlightDestination;
    public float CurrentHorizontalSpeed { get; private set; }

    private void Awake()
    {
        creature = GetComponent<Creature>();
        agent = GetComponent<NavMeshAgent>();

        if (agent != null)
        {
            if (forceZeroBaseOffset)
                agent.baseOffset = 0f;
            savedBaseOffset = agent.baseOffset;
        }
    }

    private void OnDisable()
    {
        ForceGroundImmediate();
    }

    public bool FlyToAndLand(Vector3 worldDestination)
    {
        if (!CanFly) return false;

        float flatDist = FlatDistance(transform.position, worldDestination);
        if (state == FlightState.Grounded && flatDist < minTakeoffDistance)
            return false;

        flightDestination = ResolveNavMeshPoint(worldDestination);
        resolvedLandingPoint = flightDestination;
        hasFlightDestination = true;
        wantLandAtDestination = true;
        airFightAltitude = -1f;
        swoopRun = passing = false;

        if (state == FlightState.Grounded || state == FlightState.Landing)
            BeginTakeoff();

        return true;
    }

    public bool FlyToHover(Vector3 worldDestination)
    {
        if (!CanFly) return false;

        flightDestination = worldDestination;
        hasFlightDestination = true;
        wantLandAtDestination = false;
        airFightAltitude = -1f;
        swoopRun = passing = false;

        if (state == FlightState.Grounded || state == FlightState.Landing)
            BeginTakeoff();

        return true;
    }
    
    private static Vector3 NearestPointOnCollider(Collider col, Vector3 from)
    {
        if (col == null) return from;
        Vector3 pt = col is MeshCollider { convex: false }
            ? col.ClosestPointOnBounds(from)
            : col.ClosestPoint(from);
        pt.y = col.bounds.min.y;
        return pt;
    }

    public bool EngageTarget(IDamageable target, float attackRange, float attackCooldownRemaining)
    {
        if (!CanFly || target == null || target.Down) return false;

        bool targetIsAirborne = IsTargetAirborne(target);
        Vector3 targetPos = (!targetIsAirborne && target.Body != null)
            ? NearestPointOnCollider(target.Body, transform.position)
            : target.Position;
        float flatGap = targetIsAirborne
            ? FlatDistance(transform.position, targetPos)
            : (target.Body != null ? Reach.Gap(transform.position, target.Body) : FlatDistance(transform.position, targetPos));

        // Any flyer with something to fight takes off at once and stays up until the fight is over.
        wantLandAtDestination = false;
        if (state == FlightState.Grounded || state == FlightState.Landing)
            BeginTakeoff();

        // Air-to-Air Combat: meet the target at its own height (Update climbs or drops to it).
        if (targetIsAirborne)
        {
            swoopRun = passing = false;
            // A flying creature's own altitude is its feet's height; a pivot can sit mid-body.
            float targetAltitude = target is Creature { Flight: { } targetFlight } ? targetFlight.CurrentAltitude : SampleHeightAboveGround(targetPos);
            airFightAltitude = Mathf.Max(MinAirFightAltitude, targetAltitude);

            if (state == FlightState.Swooping)
                BeginTakeoff();

            if (flatGap > attackRange * 0.9f)
            {
                flightDestination = targetPos;
                hasFlightDestination = true;
            }
            else
            {
                hasFlightDestination = false;
            }
            return true;
        }

        airFightAltitude = -1f;

        // Ranged Air-to-Ground Combat: shoots from cruise altitude, never swoops.
        if (creature.IsRanged)
        {
            swoopRun = passing = false;
            if (state == FlightState.Swooping)
                BeginTakeoff();

            if (flatGap > attackRange * 0.9f)
            {
                flightDestination = targetPos;
                hasFlightDestination = true;
            }
            else
            {
                hasFlightDestination = false;
            }
            return true;
        }

        // Melee Air-to-Ground Combat: a swoop run. Dive at the target, strike at the bottom, keep flying forward
        // while climbing back to flight height, then turn around and dive again (Update flies the run).
        // A strike shows up as the attack cooldown jumping back up since the last call.
        bool justStruck = attackCooldownRemaining > lastCooldownSeen + 0.01f;
        lastCooldownSeen = attackCooldownRemaining;
        if (groundCombatStyle == GroundCombatStyle.SwoopAndClimbBetweenAttacks)
        {
            swoopRun = true;
            diveTarget = targetPos;
            diveBody = target.Body;
            diveAtBuilding = target is Buildable;
            diveBottomGap = attackRange * 0.85f;
            if (justStruck && !passing)
                BeginPass();
            if (passing)
                return true;

            flightDestination = targetPos;
            hasFlightDestination = flatGap > diveBottomGap;
            return true;
        }

        if (flatGap > swoopTriggerDistance)
        {
            flightDestination = targetPos;
            hasFlightDestination = true;
            return true;
        }

        if (flatGap > attackRange * 0.85f)
        {
            flightDestination = targetPos;
            hasFlightDestination = true;
        }
        else
        {
            hasFlightDestination = false;
        }

        state = FlightState.Swooping;
        return true;
    }

    public void StopAndLand()
    {
        if (state == FlightState.Grounded) return;

        airFightAltitude = -1f;
        swoopRun = passing = false;
        wantLandAtDestination = true;
        LandAtNearestSpot();
    }

    // Lands on the nearest walkable spot, flying over to it first when it isn't right below.
    private void LandAtNearestSpot()
    {
        resolvedLandingPoint = ResolveNavMeshPoint(transform.position);
        flightDestination = resolvedLandingPoint;
        hasFlightDestination = FlatDistance(transform.position, resolvedLandingPoint) > 0.15f;
        state = FlightState.Landing;
    }

    // After a strike: keep flying forward while climbing back up; Update ends the pass and turns back for the next dive.
    // Off a building it pulls up away from the wall instead of flying through it.
    private void BeginPass()
    {
        Vector3 dir = Flat(transform.forward);
        Vector3 outward = Flat(transform.position - diveTarget);
        if (outward == Vector3.zero && diveBody != null)
            outward = Flat(transform.position - diveBody.bounds.center);
        if (diveAtBuilding && outward != Vector3.zero)
        {
            float into = Vector3.Dot(dir, outward);
            if (into < 0f) dir = Flat(dir - 2f * into * outward);
        }
        if (dir.sqrMagnitude < 0.0001f) dir = Vector3.forward;

        passing = true;
        passStart = transform.position;
        flightDestination = transform.position + dir * 100f;
        hasFlightDestination = true;
        BeginTakeoff();
    }

    private void BeginTakeoff()
    {
        if (state == FlightState.Grounded)
        {
            groundRef = transform.position.y - PivotHeight;
            groundRefVelocity = 0f;
        }
        state = FlightState.TakingOff;
        if (agent != null && agent.enabled)
        {
            if (agent.isOnNavMesh) agent.ResetPath();
            agent.enabled = false;
        }
    }

    private void Update()
    {
        if (creature == null) return;

        // Enforce baseOffset = 0 even when grounded if configured
        if (agent != null && agent.enabled && forceZeroBaseOffset && !Mathf.Approximately(agent.baseOffset, 0f))
        {
            agent.baseOffset = 0f;
        }

        if (!CanFly && state != FlightState.Grounded)
        {
            StopAndLand();
        }

        if (state == FlightState.Grounded)
        {
            CurrentHorizontalSpeed = agent != null && agent.enabled ? agent.velocity.magnitude : 0f;
            currentHeightAboveGround = 0f;
            return;
        }

        float flySpeed = creature.CalculatedMoveSpeed * airSpeedMultiplier;
        moveDir = Vector3.zero;

        // Horizontal movement
        if (hasFlightDestination)
        {
            Vector3 toDest = flightDestination - transform.position;
            toDest.y = 0f;
            float dist = toDest.magnitude;

            if (dist > 0.08f)
            {
                Vector3 dir = toDest / dist;
                Quaternion targetRot = Quaternion.LookRotation(dir);
                if (swoopRun)
                {
                    // On a swoop run it turns in an arc and always flies the way it faces.
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, swoopTurnSpeed * Time.deltaTime);
                    dir = Flat(transform.forward);
                }
                else
                {
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, airTurnSpeed * Time.deltaTime);
                }

                float step = Mathf.Min(dist, flySpeed * Time.deltaTime);
                transform.position += dir * step;
                moveDir = dir;
                CurrentHorizontalSpeed = step / Mathf.Max(Time.deltaTime, 0.0001f);
            }
            else
            {
                transform.position = new Vector3(flightDestination.x, transform.position.y, flightDestination.z);
                CurrentHorizontalSpeed = 0f;
                hasFlightDestination = false;

                if (wantLandAtDestination && state != FlightState.Landing)
                    LandAtNearestSpot();
            }

            // Start descending as we approach the landing point, further out from higher up so the glide stays gentle
            float approachDistance = Mathf.Max(landingApproachDistance, currentHeightAboveGround * 1.25f);
            if (wantLandAtDestination && dist <= approachDistance && (state == FlightState.Cruising || state == FlightState.TakingOff))
            {
                resolvedLandingPoint = ResolveNavMeshPoint(flightDestination);
                flightDestination = resolvedLandingPoint;
                state = FlightState.Landing;
            }
        }
        else
        {
            CurrentHorizontalSpeed = 0f;
            if (wantLandAtDestination && state != FlightState.Landing)
                LandAtNearestSpot();
        }

        if (swoopRun)
            FlySwoopRun(flySpeed);

        float groundY = FollowGround();

        // Vertical altitude handling
        switch (state)
        {
            case FlightState.TakingOff:
                currentHeightAboveGround = Mathf.MoveTowards(
                    currentHeightAboveGround,
                    HoldAltitude,
                    climbSpeed * Time.deltaTime
                );
                if (Mathf.Approximately(currentHeightAboveGround, HoldAltitude))
                {
                    state = FlightState.Cruising;
                }
                break;

            case FlightState.Cruising:
                hoverPhase += Time.deltaTime * hoverBobFrequency * Mathf.PI * 2f;
                float bobOffset = Mathf.Sin(hoverPhase) * hoverBobAmplitude;
                // Tracks a flying target's height at full climb speed; otherwise drifts gently back to cruise.
                currentHeightAboveGround = Mathf.MoveTowards(
                    currentHeightAboveGround,
                    HoldAltitude + bobOffset,
                    (airFightAltitude >= 0f ? climbSpeed : climbSpeed * 0.5f) * Time.deltaTime
                );
                break;

            case FlightState.Swooping:
                // On a swoop run the dive follows a curve that reaches strike height just as the target comes into reach.
                float diveHeight = swoopRun
                    ? Mathf.Lerp(swoopAttackHeight, HoldAltitude,
                        Mathf.InverseLerp(diveBottomGap, DiveStartDistance(flySpeed), FlatDistance(transform.position, diveTarget)))
                    : swoopAttackHeight;
                currentHeightAboveGround = Mathf.MoveTowards(
                    currentHeightAboveGround,
                    diveHeight,
                    descendSpeed * 1.25f * Time.deltaTime
                );
                break;

            case FlightState.Landing:
                // Glides down in a straight line to the touchdown point and eases off near the ground, instead of
                // dropping fast and skimming in.
                float remainingHoriz = hasFlightDestination ? FlatDistance(transform.position, resolvedLandingPoint) : 0f;
                float landingSpeed = descendSpeed;
                if (remainingHoriz > 0.1f && flySpeed > 0.1f)
                    landingSpeed = currentHeightAboveGround / Mathf.Max(remainingHoriz / flySpeed, 0.05f);
                landingSpeed = Mathf.Min(landingSpeed, Mathf.Clamp(currentHeightAboveGround * 3f, 0.75f, descendSpeed));

                currentHeightAboveGround = Mathf.MoveTowards(
                    currentHeightAboveGround,
                    0f,
                    landingSpeed * Time.deltaTime
                );

                // Touches down once its feet are down and it has settled onto the landing spot's height.
                if (currentHeightAboveGround <= 0.01f && !hasFlightDestination && Mathf.Abs(groundRef - resolvedLandingPoint.y) < 0.05f)
                {
                    CompleteLanding();
                    return;
                }
                break;
        }

        ApplyVerticalPosition(groundY);
    }

    // Swoop run, each frame: the pass ends once the flier has flown on far enough and climbed most of the way back,
    // then it heads back at the target. It dives only when lined up with the target and close enough; otherwise it
    // climbs while it turns.
    private void FlySwoopRun(float flySpeed)
    {
        if (passing)
        {
            if (FlatDistance(transform.position, passStart) < swoopPassDistance || currentHeightAboveGround < HoldAltitude * 0.7f)
                return;
            passing = false;
            flightDestination = diveTarget;
            hasFlightDestination = true;
        }

        float gap = FlatDistance(transform.position, diveTarget);
        bool linedUp = gap < diveBottomGap + 0.5f || Vector3.Angle(Flat(transform.forward), Flat(diveTarget - transform.position)) < 45f;
        if (linedUp && gap <= DiveStartDistance(flySpeed))
            state = FlightState.Swooping;
        else if (state == FlightState.Swooping)
            state = FlightState.TakingOff;
    }

    // Far enough out that the dive reaches strike height by the time the target is in reach, at this flier's speed.
    private float DiveStartDistance(float flySpeed) =>
        Mathf.Max(swoopTriggerDistance, diveBottomGap + (HoldAltitude - swoopAttackHeight) * flySpeed / (descendSpeed * 1.25f));

    // The ground height the flier holds its altitude over. It eases over a cliff, slope or rock instead of snapping to
    // it, looks ahead so it climbs before rising ground, and settles onto the landing spot's height to touch down.
    private float FollowGround()
    {
        Vector3 pos = transform.position;
        groundBelow = SampleGroundY(pos);
        float target = groundBelow;
        if (moveDir != Vector3.zero)
        {
            float lookAhead = Mathf.Max(terrainLookAhead, CurrentHorizontalSpeed * terrainSmoothTime * 1.5f);
            target = Mathf.Max(target, Mathf.Max(SampleGroundY(pos + moveDir * (lookAhead * 0.5f)), SampleGroundY(pos + moveDir * lookAhead)));
        }
        if (state == FlightState.Landing)
            target = Mathf.Lerp(resolvedLandingPoint.y, target, FlatDistance(pos, resolvedLandingPoint) - 0.25f);
        groundRef = Mathf.SmoothDamp(groundRef, target, ref groundRefVelocity, terrainSmoothTime);
        return groundRef;
    }

    private void ApplyVerticalPosition(float groundY)
    {
        Vector3 pos = transform.position;
        // The feet never go below the ground right underneath, and the pivot sits its offset above the feet.
        pos.y = Mathf.Max(groundY + currentHeightAboveGround, groundBelow) + PivotHeight;
        transform.position = pos;
    }

    private void CompleteLanding()
    {
        airFightAltitude = -1f;
        swoopRun = passing = false;
        currentHeightAboveGround = 0f;
        state = FlightState.Grounded;
        hasFlightDestination = false;
        wantLandAtDestination = false;
        CurrentHorizontalSpeed = 0f;

        if (NavMesh.SamplePosition(resolvedLandingPoint, out NavMeshHit hit, 5f, NavMesh.AllAreas))
            resolvedLandingPoint = hit.position;

        transform.position = resolvedLandingPoint + Vector3.up * PivotHeight;

        if (agent != null && !creature.Down)
        {
            agent.baseOffset = forceZeroBaseOffset ? 0f : savedBaseOffset;
            agent.enabled = true;
            agent.Warp(resolvedLandingPoint);
        }
    }

    public void ForceGroundImmediate()
    {
        if (state == FlightState.Grounded) return;
        resolvedLandingPoint = ResolveNavMeshPoint(transform.position);
        CompleteLanding();
    }

    private Vector3 ResolveNavMeshPoint(Vector3 desiredPos)
    {
        if (NavMesh.SamplePosition(desiredPos, out NavMeshHit hit, 5f, NavMesh.AllAreas))
            return hit.position;

        // High in the air the search may not reach down to the NavMesh: search again from the ground under the point.
        float y = SampleGroundY(desiredPos);
        Vector3 ground = new Vector3(desiredPos.x, y, desiredPos.z);
        if (NavMesh.SamplePosition(ground, out hit, 5f, NavMesh.AllAreas))
            return hit.position;
        return ground;
    }

    private float SampleGroundY(Vector3 worldPos)
    {
        Vector3 rayOrigin = new Vector3(worldPos.x, worldPos.y + 15f, worldPos.z);
        var hits = Physics.RaycastAll(rayOrigin, Vector3.down, 40f, groundMask, QueryTriggerInteraction.Ignore);
        float highestGround = float.NegativeInfinity;

        for (int i = 0; i < hits.Length; i++)
        {
            var col = hits[i].collider;
            if (col.GetComponentInParent<Creature>() != null) continue;
            if (col.GetComponentInParent<Buildable>() != null) continue;
            if (col.GetComponentInParent<UFO>() != null) continue;

            if (hits[i].point.y > highestGround)
                highestGround = hits[i].point.y;
        }

        if (highestGround > float.NegativeInfinity)
            return highestGround;

        if (NavMesh.SamplePosition(new Vector3(worldPos.x, 0f, worldPos.z), out NavMeshHit navHit, 5f, NavMesh.AllAreas))
            return navHit.position.y;

        return 0f;
    }

    private float SampleHeightAboveGround(Vector3 worldPos)
    {
        return Mathf.Max(0f, worldPos.y - SampleGroundY(worldPos));
    }

    public static bool IsTargetAirborne(IDamageable target)
    {
        if (target == null) return false;
        if (target is UFO) return true;
        if (target is Creature c) return c.IsAirborne;
        return false;
    }

    private static float FlatDistance(Vector3 a, Vector3 b)
    {
        return Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
    }

    private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z).normalized;
}