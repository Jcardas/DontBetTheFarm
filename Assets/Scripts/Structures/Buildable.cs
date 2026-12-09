using System.Collections;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

// A Buildable now owns its broken state and repair logic.
// No separate repair component is needed.
public abstract class Buildable : MonoBehaviour, IDamageable
{
    [Header("Buildable Settings")]
    [SerializeField] protected string buildableName;
    [SerializeField] protected int maxHealth;
    [SerializeField] protected int buildingCost;
    [SerializeField] protected ResourceType resourceType;
    [SerializeField] private bool canBeRemoved = true;
    [Range(0f, 1f)]
    [SerializeField] private float removeRefundRatio = 0.5f;

    [Header("Repair Settings")]
    [SerializeField] private bool startsBroken;

    [Header("Models")]
    [SerializeField] private GameObject repairedVisual;
    [SerializeField] private GameObject brokenVisual;
    
    [Header("AudioSource")]
    [SerializeField] private AudioSource audioSource;

    [Header("Sound Effects")]
    [SerializeField] private SoundObject buildSound;
    [SerializeField] private SoundObject destroySound;
    [SerializeField] private SoundObject repairSound;

    private NavMeshObstacle obstacle;

    protected virtual GameConstants.BuildingStats ConfiguredStats => GameConstants.Instance.BaseBuilding;
    public virtual (ResourceType, int) CostAndResource => (resourceType, buildingCost);
    public string BuildableName => string.IsNullOrWhiteSpace(buildableName) ? gameObject.name : buildableName;
    public int MaxHealth => maxHealth;
    public int CurrentHealth { get; private set; }
    public bool Down => CurrentHealth <= 0;
    public Vector3 Position => transform.position;
    public Collider Body { get; private set; }
    public Transform GroundElement { get; private set; }

    public bool IsBroken { get; private set; }
    public bool NeedsRepair => IsBroken || CurrentHealth < maxHealth;
    public int RepairWoodCost
    {
        get
        {
            if (!NeedsRepair || maxHealth <= 0) return 0;

            int maxRepairCost = Mathf.FloorToInt(buildingCost * 0.5f);
            float missingHealthFraction = (maxHealth - CurrentHealth) / (float)maxHealth;
            return Mathf.Min(maxRepairCost, Mathf.Max(1, Mathf.CeilToInt(missingHealthFraction * maxRepairCost)));
        }
    }
    public virtual bool CanBeRemoved => canBeRemoved;
    public float RemoveRefundRatio => removeRefundRatio;
    public GameObject BrokenVisual => brokenVisual;
    public GameObject RepairedVisual => repairedVisual;
    
    public AudioSource AudioSource => audioSource;

    protected virtual void Awake()
    {
        obstacle = GetComponent<NavMeshObstacle>();
        if (!TryGetComponent<BuildingHealthBar>(out _)) gameObject.AddComponent<BuildingHealthBar>();
        IsBroken = startsBroken;
        UpdateVisuals();

        foreach (Transform child in GetComponentsInChildren<Transform>(true))
        {
            if (child.name != "Ground") continue;
            GroundElement = child;
            break;
        }

        Body = GroundElement && GroundElement.TryGetComponent(out Collider ground)
            ? ground
            : GetComponent<Collider>();

        if (!Body) Body = GetComponentInChildren<Collider>();
        if (!Body) Debug.LogWarning($"{name} needs a collider for repair movement.", this);

        CurrentHealth = IsBroken ? 0 : maxHealth;
    }

    protected virtual void Reset()
    {
        GameConstants.BuildingStats stats = ConfiguredStats;
        maxHealth = stats.MaxHealth;
        CurrentHealth = maxHealth;
        buildingCost = stats.BuildingCost;
        resourceType = stats.ResourceType;
    }

    public virtual void Build()
    {
        SoundManager.Instance.PlaySFX(buildSound, audioSource);
    }

    public virtual void Remove()
    {
        if (!CanBeRemoved) return;

        var (refundType, baseCost) = CostAndResource;
        int refund = Mathf.FloorToInt(baseCost * removeRefundRatio);
        if (refund > 0 && ResourceManager.Instance != null)
        {
            ResourceManager.Instance.Deposit(refundType, refund);
        }

        if (BuildingManager.Instance != null)
        {
            BuildingManager.Instance.UnregisterBuilding(this);
            BuildingManager.Instance.RequestNavMeshRefresh();
        }

        Debug.Log($"{BuildableName} has been removed (refunded {refund} {refundType}).");
        
        SoundManager.Instance.PlaySFX(destroySound);
        Destroy(gameObject);
    }

    // Spend wood only after the repair work has finished.
    public virtual bool TryRepair()
    {
        if (!NeedsRepair || !ResourceManager.Spend(ResourceType.Wood, RepairWoodCost))
            return false;

        IsBroken = false;
        OnRepaired();
        UpdateVisuals();
        return true;
    }

    [ContextMenu("Break (Test)")]
    public void Break()
    {
        if (IsBroken) return;
        IsBroken = true;

        UpdateVisuals();
        OnBroken();

        StartCoroutine(RefreshNavMeshAfterBreak());
    }

    protected virtual void OnRepaired() => Repair(maxHealth);

    protected virtual void OnBroken()
    {
        CurrentHealth = 0;
        SoundManager.Instance.PlaySFX(destroySound);
        HandleDestroyed();
    }

    protected virtual void Repair(int amount)
    {
        CurrentHealth = Mathf.Clamp(
            CurrentHealth + amount, 0, maxHealth
        );
        SoundManager.Instance.PlaySFX(repairSound, audioSource);
    }

    private void UpdateVisuals()
    {
        if (repairedVisual) repairedVisual.SetActive(!IsBroken);
        if (brokenVisual) brokenVisual.SetActive(IsBroken);
        if (obstacle) obstacle.enabled = !IsBroken;
        // Refresh cached outline renderers whenever the active visual mesh swaps.
        if (TryGetComponent(out Highlight highlight)) highlight.Refresh();
    }

    public void ApplyDamage(int damage)
    {
        TakeDamage(damage);
    }

    public virtual void TakeDamage(int damage)
    {
        if (IsBroken || damage <= 0) return;

        CurrentHealth = Mathf.Max(
            0, CurrentHealth - damage
        );

        if (CurrentHealth == 0)
            Break();
    }

    protected virtual void HandleDestroyed()
    {
        Debug.Log(BuildableName + " destroyed!");    }

    private IEnumerator RefreshNavMeshAfterBreak()
    {
        yield return null;

        foreach (NavMeshSurface surface in
            FindObjectsByType<NavMeshSurface>(FindObjectsSortMode.None))
        {
            if (surface.isActiveAndEnabled)
                surface.BuildNavMesh();
        }
    }
}