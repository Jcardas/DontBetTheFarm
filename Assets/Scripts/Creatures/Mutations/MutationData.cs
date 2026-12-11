using System;
using UnityEngine;

[Serializable]
[Flags]
public enum SlotType
{
    None  = 0,
    Head  = 1 << 0, // 1
    Back  = 1 << 1, // 2
    Limbs = 1 << 2, // 4
    Tail  = 1 << 3  // 8
}

/// <summary>
/// ScriptableObject definition for a creature mutation, including its visual part, compatible slots, and stat effects.
/// CreatureMutator reads these assets when equipping parts; mutation menus use the same data for labels, icons, and costs.
/// </summary>
[CreateAssetMenu(fileName = "NewMutation", menuName = "Creatures/Mutation")]
public class MutationData : ScriptableObject
{
    [Header("Identity & Compatibility")]
    [Tooltip("Name shown for this mutation in research and loadout interfaces.")]
    public string mutationName;
    [Tooltip("Technology cost required to unlock or apply this mutation.")]
    public int mutationCost = 0;
    [Tooltip("Difficulty added to a creature's wave rating while this mutation is equipped.")]
    [Min(0)] public int difficultyRating = 1;
    [Tooltip("Bitmask of slots where this part can legally attach (e.g. Limbs + Tail for Scythe)")]
    public SlotType allowedSlots; // Uses Flags enum

    [Tooltip("Enable when the visual prefab contains separate _L and _R parts so CreatureMutator can keep the side matching each socket.")]
    public bool pairedPrefab;
    
    [Tooltip("Prefab instantiated under each compatible creature socket when equipped.")]
    public GameObject prefab;

    [Tooltip(
        "The sprite used in the UI to represent this mutation. It should be a square image with a transparent background, and the mutation should be centered in the image.")]
    public Sprite prefabSprite;
    
    [Tooltip("Uniform scale multiplier for the instantiated mutation visual, before the creature's socket scale factor.")]
    public float localScale = 1f;

    [Header("Capabilities Granted")]
    [Tooltip("Additional work, flight, or combat capabilities granted while equipped.")]
    public CreatureCapabilities grantedCapabilities;

    [Header("Stat Modifiers")]
    [Tooltip("Flat health added to the creature's maximum health.")]
    public int bonusMaxHealth = 0;
    [Tooltip("Percentage of incoming damage prevented (0 to 100).")]
    [Range(0f, 100f)] public float damageResistance = 0f;
    [Tooltip("Flat movement speed added to the creature's base speed.")]
    public float bonusMoveSpeed = 0f;
    [Tooltip("Flat damage added to each default attack.")]
    public int bonusAttackDamage = 0;
    [Tooltip("Flat distance added to the creature's attack range.")]
    public float bonusAttackRange = 0f;
    [Tooltip("Flat value added to the creature's attacks per second.")]
    public float bonusAttackSpeed = 0f;
    [Tooltip("Flat distance added to the creature's target-search radius.")]
    public float bonusViewRadius = 0f;

    [Header("Attack Replacement (Optional)")]
    [Tooltip("Mark when this mutation supplies a replacement attack instead of only modifying base attacks.")]
    public bool overridesAttack;              // True for Laser Eye or Fire Breath
    // public AttackType replacementAttackType;  // Melee, RangedLaser, RangedAoEFire
    
    [Header("Extra Description (Optional)")]
    [Tooltip("Additional effect text shown in mutation descriptions.")]
    [TextArea(3, 10)] public string extraDescription; // e.g., "This mutation allows the creature to breathe fire, dealing AoE damage to enemies in front of it
    
    // Add inside MutationData.cs:
    public string GetEffectSummary()
    {
        var effects = new System.Collections.Generic.List<string>();

        // Stat Modifiers
        if (bonusMaxHealth != 0)
            effects.Add($"{bonusMaxHealth:+#;-#} Max Health");

        if (damageResistance != 0f)
            effects.Add($"{damageResistance:+#;-#}% Damage Resistance");

        if (bonusMoveSpeed != 0f)
            effects.Add($"{bonusMoveSpeed:+#.##;-#.##}x Move Speed");

        if (bonusAttackDamage != 0)
            effects.Add($"{bonusAttackDamage:+#;-#} Attack Damage");

        if (bonusAttackRange != 0f)
            effects.Add($"{bonusAttackRange * 100f:+#;-#}% Attack Range");

        if (bonusAttackSpeed != 0f)
            effects.Add($"{bonusAttackSpeed:+#.##;-#.##} Attack Speed");

        if (bonusViewRadius != 0f)
            effects.Add($"{bonusViewRadius:+#.##;-#.##} Vision Radius");

        // Granted Capabilities (Flags enum)
        if (grantedCapabilities != 0)
        {
            foreach (CreatureCapabilities cap in System.Enum.GetValues(typeof(CreatureCapabilities)))
            {
                if (cap == 0) continue;
                if ((grantedCapabilities & cap) != 0)
                {
                    string formatted = System.Text.RegularExpressions.Regex.Replace(cap.ToString(), "(\\B[A-Z])", " $1");
                    effects.Add($"Grants {formatted}");
                }
            }
        }

        // Attack Replacement & Extra Description
        if (overridesAttack)
            effects.Add("Replaces Basic Attack");

        if (!string.IsNullOrWhiteSpace(extraDescription))
            effects.Add(extraDescription.Trim());

        return effects.Count > 0 ? string.Join(", ", effects) : "No stat modifiers";
    }
    
}