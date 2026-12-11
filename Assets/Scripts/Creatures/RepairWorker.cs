
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Provides repair eligibility checks and a helper that sends an eligible creature toward a building collider.
/// It reads the required Creature component and permits repairs for farmers or creatures with hammer limbs.
/// </summary>
[RequireComponent(typeof(Creature))]
public class RepairWorker : MonoBehaviour
{
    [Tooltip("Allow this creature to repair buildings as a farmer, regardless of mutation capabilities.")]
    [SerializeField] private bool isFarmer;
    [Tooltip("Whether the creature currently has hammer limbs that permit building repairs.")]
    [SerializeField] private bool hasHammerLimbs;

    private Creature creature;

    public bool CanRepair =>
        creature != null &&
        !creature.Down &&
        (isFarmer || hasHammerLimbs);

    private void Awake()
    {
        creature = GetComponent<Creature>();
    }

    public void SetHammerLimbs(bool value)
    {
        hasHammerLimbs = value;
    }

    public bool WalkTo(Collider target)
    {
        if (!CanRepair || !target)
            return false;

        NavMeshAgent agent = creature.NavMeshAgent;

        if (!agent || !agent.enabled || !agent.isOnNavMesh)
            return false;

        creature.CreatureBrain.Obey();
        Reach.WalkTo(agent, target);
        creature.CreatureBrain.SetGuardPost(agent.destination);

        return true;
    }

    public void Stop()
    {
        if (creature != null &&
            creature.NavMeshAgent != null &&
            creature.NavMeshAgent.isOnNavMesh)
        {
            creature.NavMeshAgent.ResetPath();
        }
    }
}
