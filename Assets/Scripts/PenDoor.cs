
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Opens and closes a pen's sliding gates when a standing farm animal approaches the doorway.
/// Add it to an AnimalPen prefab and assign the gate transforms, center point, and opening range to match its fence model.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(AnimalPen))]
public class PenDoor : MonoBehaviour
{
    [Header("Existing Gate Models")]
    [Tooltip("Left gate transform; resolved by its expected name when not assigned.")]
    [SerializeField] private Transform leftGate;
    [Tooltip("Right gate transform; resolved by its expected name when not assigned.")]
    [SerializeField] private Transform rightGate;
    [Tooltip("Optional doorway center used for proximity checks; otherwise the gate midpoint is used.")]
    [SerializeField] private Transform gateCenter;

    [Header("Sliding Animation")]
    [Tooltip("Distance each gate panel slides outward from its closed position, in metres.")]
    [SerializeField] private float slideDistance = 1.6f;
    [Tooltip("Seconds required for a gate to move between fully closed and fully open.")]
    [SerializeField] private float secondsToOpen = 0.5f;
    [Tooltip("Horizontal distance from the doorway that triggers the gates to open for a farm animal.")]
    [SerializeField] private float openWhenAnimalWithin = 3f;

    [Header("Animal Proximity Scan")]
    [Tooltip("Seconds between searches for farm animal agents and gate proximity updates.")]
    [SerializeField] private float scanEverySeconds = 0.6f;

    private Vector3 leftClosedPosition;
    private Vector3 rightClosedPosition;
    private Vector3 doorwayPosition;
    private bool hasGates;
    private float openness;
    private float nextScan;
    private int gateAreaBit;

    private readonly List<Animal> animals = new();

    private void Start()
    {
        if (!leftGate) leftGate = FindNamedGate("fencegatel");
        if (!rightGate) rightGate = FindNamedGate("fencegater");

        hasGates = leftGate && rightGate;

        if (!hasGates)
        {
            Debug.LogWarning("Assign FenceGate L and FenceGate R.", this);
        }
        else
        {
            leftClosedPosition =
                transform.InverseTransformPoint(leftGate.position);

            rightClosedPosition =
                transform.InverseTransformPoint(rightGate.position);

            doorwayPosition = gateCenter
                ? transform.InverseTransformPoint(gateCenter.position)
                : (leftClosedPosition + rightClosedPosition) * 0.5f;
        }

        

        RefreshAnimalsAndAreaMasks();
    }

    private void Update()
    {
        if (Time.time >= nextScan)
            RefreshAnimalsAndAreaMasks();

        if (!hasGates) return;

        float target = IsAnimalNearDoor() ? 1f : 0f;

        openness = Mathf.MoveTowards(
            openness,
            target,
            Time.deltaTime / Mathf.Max(0.05f, secondsToOpen));

        float distance = Mathf.SmoothStep(0f, slideDistance, openness);

        leftGate.position = transform.TransformPoint(
            leftClosedPosition + Vector3.left * distance);

        rightGate.position = transform.TransformPoint(
            rightClosedPosition + Vector3.right * distance);
    }

    private void RefreshAnimalsAndAreaMasks()
    {
        nextScan = Time.time + Mathf.Max(0.15f, scanEverySeconds);
        animals.Clear();

        foreach (NavMeshAgent agent in
            FindObjectsByType<NavMeshAgent>(FindObjectsSortMode.None))
        {
            if (!agent) continue;

            Animal animal = agent.GetComponentInParent<Animal>();
            bool isAnimal = animal != null && animal.Team == GameConstants.Team.Farm;

            if (gateAreaBit != 0)
            {
                int wanted = isAnimal
                    ? agent.areaMask | gateAreaBit
                    : agent.areaMask & ~gateAreaBit;

                if (agent.areaMask != wanted)
                    agent.areaMask = wanted;
            }

            if (isAnimal && !animals.Contains(animal))
                animals.Add(animal);
        }
    }

    private bool IsAnimalNearDoor()
    {
        Vector3 door = transform.TransformPoint(doorwayPosition);
        float maxDistanceSquared =
            openWhenAnimalWithin * openWhenAnimalWithin;

        foreach (Animal animal in animals)
        {
            if (!animal ||
                !animal.gameObject.activeInHierarchy ||
                animal.Down ||
                animal.Team != GameConstants.Team.Farm)
                continue;

            Vector3 difference = animal.transform.position - door;
            difference.y = 0f;

            if (difference.sqrMagnitude <= maxDistanceSquared)
                return true;
        }

        return false;
    }

    private Transform FindNamedGate(string normalizedName)
    {
        foreach (Transform part in
            GetComponentsInChildren<Transform>(true))
        {
            string key = part.name
                .Replace(" ", "")
                .Replace("_", "")
                .Replace("-", "")
                .ToLowerInvariant();

            if (key == normalizedName)
                return part;
        }

        return null;
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 center;

        if (gateCenter)
            center = gateCenter.position;
        else if (leftGate && rightGate)
            center = (leftGate.position + rightGate.position) * 0.5f;
        else
            return;

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(center, openWhenAnimalWithin);
    }
}
