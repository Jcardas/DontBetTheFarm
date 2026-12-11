using UnityEngine;

/// <summary>
/// Buildable crop plot that grows wheat over time and deposits Hay when harvested.
/// Configure its wheat visual and materials on the field prefab; Gatherer harvest orders invoke HarvestWheat.
/// </summary>
public class WheatField : Buildable
{
    [Header("Wheat Growth")]
    [Tooltip("Transform of the wheat mesh whose local Y scale represents crop growth.")]
    [SerializeField] private Transform wheatVisual;
    [Tooltip("Seconds for a crop to grow from the starting scale to maturity.")]
    [SerializeField] private float growTime = 15f;
    [Tooltip("Initial local Y scale applied when a new crop begins.")]
    [SerializeField] private float startingYScale = 0.15f;
    [Tooltip("Local Y scale applied when the crop is fully grown.")]
    [SerializeField] private float fullyGrownYScale = 1f;
    [Tooltip("Hay deposited when one mature crop is harvested.")]
    [SerializeField] private int wheatPerHarvest = 1;

    [Header("Wheat Materials")]
    [Tooltip("Material applied to the wheat mesh while the crop is growing.")]
    [SerializeField] private Material growingMaterial;
    [Tooltip("Material applied when the crop reaches maturity.")]
    [SerializeField] private Material matureMaterial;
    
    [Header("Sound Effects")]
    [Tooltip("Sound played when a mature crop is harvested.")]
    [SerializeField] private SoundObject harvestSound;

    [Tooltip("Whether the current crop has finished growing and can be harvested.")]
    public bool mature = false;

    private float growthTimer;
    private Renderer[] wheatRenderers;

    protected override GameConstants.BuildingStats ConfiguredStats =>
        GameConstants.Instance.BaseWheatField;

    private void Start()
    {
        buildableName = "Wheat Field";
        wheatPerHarvest = GameConstants.Instance.WheatPerHarvest;

        if (wheatVisual == null)
        {
            // Wheat Mesh
            foreach (Transform child in GetComponentsInChildren<Transform>(true))
            {
                if (child.name == "WheatPlane")
                {
                    wheatVisual = child;
                    break;
                }
            }
        }

        if (wheatVisual == null)
        {
            Debug.LogError("WheatField: Assign WheatPlane to Wheat Visual.", this);
            enabled = false;
            return;
        }

        wheatRenderers = wheatVisual.GetComponentsInChildren<Renderer>(true);
        StartNewCrop();
    }

    private void Update()
    {
        if (IsBroken || mature || wheatVisual == null)
            return;

        growthTimer += Time.deltaTime;
        float progress = Mathf.Clamp01(growthTimer / Mathf.Max(growTime, 0.01f));
        SetWheatHeight(Mathf.Lerp(startingYScale, fullyGrownYScale, progress));

        if (progress >= 1f)
        {
            mature = true;
            SetWheatMaterial(matureMaterial);
        }
    }

    private void SetWheatHeight(float yScale)
    {
        Vector3 scale = wheatVisual.localScale;
        scale.y = yScale;
        wheatVisual.localScale = scale;
    }

    private void SetWheatMaterial(Material material)
    {
        if (material == null || wheatRenderers == null) return;

        foreach (Renderer renderer in wheatRenderers)
        {
            if (renderer == null) continue;

            Material[] slots = renderer.sharedMaterials;
            for (int i = 0; i < slots.Length; i++)
                slots[i] = material;
            renderer.sharedMaterials = slots;
        }
    }

    private void StartNewCrop()
    {
        growthTimer = 0f;
        mature = false;
        if (wheatVisual != null)
            SetWheatHeight(startingYScale);
        SetWheatMaterial(growingMaterial);
    }

    protected override void OnBroken()
    {
        base.OnBroken();
        StartNewCrop();
    }

    protected override void OnRepaired()
    {
        base.OnRepaired();
        StartNewCrop();
    }

    public void HarvestWheat()
    {
        if (IsBroken || !mature)
            return;

        ResourceManager store = ResourceManager.Nearest(transform.position);
        if (store != null)
            store.Deposit(ResourceType.Hay, wheatPerHarvest);

        SoundManager.Instance.PlaySFX(harvestSound, audioSource: AudioSource);

        StartNewCrop();
    }
}
