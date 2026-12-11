using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using TMPro;
#if UNITY_EDITOR
using UnityEditor;
#endif

public enum ResourceType { Wood, Hay, Technology }

/// <summary>
/// Stores the shared Wood, Hay, and Technology totals and updates their TextMeshPro HUD labels.
/// Add one to the gameplay scene and assign the three value labels, or use the expected HUD object names for automatic binding.
/// </summary>
[ExecuteAlways]
public class ResourceManager : MonoBehaviour
{
    [Tooltip("TextMeshPro label showing the current Wood total; can be discovered by its HUD object name when empty.")]
    [SerializeField] private TMP_Text woodValue;
    [Tooltip("TextMeshPro label showing the current Hay total; can be discovered by its HUD object name when empty.")]
    [SerializeField] private TMP_Text hayValue;
    [Tooltip("TextMeshPro label showing the current Technology total; can be discovered by its HUD object name when empty.")]
    [SerializeField] private TMP_Text technologyValue;
    public static ResourceManager Instance { get; private set; }
    
    static readonly List<ResourceManager> all = new();
    static readonly Dictionary<ResourceType, int> totals = new();
    public static event Action<ResourceType, int> OnResourceDeposited;
    private static TMP_SpriteAsset resourceIconAsset;

    public static TMP_SpriteAsset ResourceIconAsset
    {
        get
        {
            if (resourceIconAsset == null)
                resourceIconAsset = Resources.Load<TMP_SpriteAsset>("Sprite Assets/ResourceIcons");
            return resourceIconAsset;
        }
    }

    public static Sprite GetResourceIcon(ResourceType type)
    {
        TMP_SpriteAsset asset = ResourceIconAsset;
        if (asset == null) return null;

        TMP_SpriteCharacter character = asset.spriteCharacterTable.FirstOrDefault(sprite => sprite.name == type.ToString());
        return character?.glyph is TMP_SpriteGlyph glyph ? glyph.sprite : null;
    }

    private void Awake()
    {
        if (!Application.isPlaying)
        {
            BindResourceTexts();
            return;
        }

        Body = GetComponentInChildren<Collider>();
        
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        BindResourceTexts();
        
        totals[ResourceType.Wood] = 5;
        totals[ResourceType.Hay] = 5;
        totals[ResourceType.Technology] = 0;
    }

    void Update()
    {
        if (!Application.isPlaying) return;
        UpdateResourceHUD();
    }

    // Clears totals between plays even when "Reload Domain" is turned off in Enter Play Mode settings.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetTotals() => totals.Clear();

    public Collider Body { get; private set; }

    void OnEnable()
    {
        BindResourceTexts();

        if (Application.isPlaying)
            all.Add(this);
    }

    void OnDisable()
    {
        if (Application.isPlaying)
            all.Remove(this);
    }

    private void BindResourceTexts()
    {
        if (woodValue != null && hayValue != null && technologyValue != null)
            return;

        TMP_Text[] allTexts = FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        bool changed = false;

        foreach (TMP_Text tmp in allTexts)
        {
            if (woodValue == null && tmp.gameObject.name == "WoodValueText")
            {
                woodValue = tmp;
                changed = true;
            }
            else if (hayValue == null && tmp.gameObject.name == "HayValueText")
            {
                hayValue = tmp;
                changed = true;
            }
            else if (technologyValue == null && tmp.gameObject.name == "TechnologyValueText")
            {
                technologyValue = tmp;
                changed = true;
            }
        }

#if UNITY_EDITOR
        if (!Application.isPlaying && changed)
        {
            EditorUtility.SetDirty(this);
        }
#endif
    }

    public static int Count(ResourceType type) => totals.TryGetValue(type, out int n) ? n : 0;

    public void Deposit(ResourceType type, int amount)
    {
        totals[type] = Count(type) + amount;
        if (type == ResourceType.Technology && amount > 0)
            SoundManager.Instance?.PlayTechnology();

        OnResourceDeposited?.Invoke(type, amount);
    }

    public static ResourceManager Nearest(Vector3 from) =>
        all.Where(s => s != null)
           .OrderBy(s => s.Body != null ? Reach.Gap(from, s.Body)
                                        : Vector3.Distance(from, s.transform.position))
           .FirstOrDefault();
       
    public static bool Spend(ResourceType type, int amount)
    {
        if (amount < 0 || Count(type) < amount)
            return false;
        
        totals[type] = Count(type) - amount;
        
        return true;
    }
    
    void UpdateResourceHUD()
    {
        UpdateResourceText(woodValue, ResourceType.Wood);
        UpdateResourceText(hayValue, ResourceType.Hay);
        UpdateResourceText(technologyValue, ResourceType.Technology);
    }

    private static void UpdateResourceText(TMP_Text text, ResourceType type)
    {
        if (text == null) return;
        text.spriteAsset = ResourceIconAsset;
        text.alignment = TextAlignmentOptions.Center;
        text.text = $"<voffset=-0.1em><sprite name=\"{type}\"></voffset><space=0.5em>{Count(type)}";
    }

    public static int GetResourceAmount(ResourceType type)
    {
        return Count(type);
    }
}