using System.Collections.Generic;
using System.Linq;
using UnityEngine;



// Something gatherers harvest, like a tree. When used up it shrinks to a sapling and grows back
// (design: trees regrow, but slower than a sawmill). Needs a collider, on it or a child, so it can be clicked and reached.
/// <summary>
/// Harvestable resource source that shrinks when depleted and regrows after a delay.
/// Add it to a collider-backed tree or similar resource prefab; Gatherer harvests it and ResourceManager receives the yield.
/// </summary>
public class ResourceNode : MonoBehaviour
{
    static readonly List<ResourceNode> all = new();

    [Tooltip("Resource kind deposited when this node is harvested.")]
    public ResourceType type = ResourceType.Wood;
    [Tooltip("Amount held by the node before it becomes empty; Awake replaces this value with GameConstants.TreeWoodAmount.")]
    public int amount = 20;
    [Tooltip("Seconds required to regrow from empty to full size; Awake replaces this value with GameConstants.TreeRegrowSeconds.")]
    public float regrowSeconds = 30f;

    int left;
    float emptiedAt;
    Vector3 fullScale;
    
    [Header("Sound Effects")]
    [Tooltip("Sound played when resource is taken from this node.")]
    [SerializeField] private SoundObject woodHarvestSound;
    
    [Header("AudioSource")]
    [Tooltip("Optional source used for the node's harvest sound; SoundManager's fallback is used when empty.")]
    [SerializeField] private AudioSource audioSource;

    public bool Empty => left <= 0;
    public Collider Body { get; private set; }

    void Awake()
    {
        amount = GameConstants.Instance.TreeWoodAmount;
        regrowSeconds = GameConstants.Instance.TreeRegrowSeconds;
        left = amount;
        fullScale = transform.localScale;
        Body = GetComponentInChildren<Collider>();
    }

    void OnEnable() => all.Add(this);
    void OnDisable() => all.Remove(this);

    // Removes up to `wanted` and returns how much was actually taken.
    public int Take(int wanted)
    {
        int taken = Mathf.Min(wanted, left);
        left -= taken;
        if (taken > 0)
            SoundManager.Instance?.PlaySFX(woodHarvestSound, audioSource);
        if (Empty) emptiedAt = Time.time;
        return taken;
    }

    void Update()
    {
        if (!Empty) return;
        float grown = (Time.time - emptiedAt) / regrowSeconds;
        transform.localScale = fullScale * Mathf.Lerp(0.35f, 1f, grown);
        if (grown >= 1f) left = amount;
    }

    public static ResourceNode Nearest(Vector3 from, ResourceType type) =>
        all.Where(n => n.type == type && !n.Empty).OrderBy(n => Reach.Gap(from, n.Body)).FirstOrDefault();
}
