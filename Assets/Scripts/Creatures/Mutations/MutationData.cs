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

[CreateAssetMenu(fileName = "NewMutation", menuName = "Creatures/Mutation")]
public class MutationData : ScriptableObject
{
    [Header("Identity & Compatibility")]
    public string mutationName;
    public int mutationCost = 0;
    [Min(0)] public int difficultyRating = 1;
    [Tooltip("Bitmask of slots where this part can legally attach (e.g. Limbs + Tail for Scythe)")]
    public SlotType allowedSlots; // Uses Flags enum

    public bool pairedPrefab; // True if the prefab has two meshes (One named "Name"_L and one named "Name"_R) for left/right limbs like wings, false if the prefab has a single mesh for head, back, tail, or a single limb like a tentacle.
    
    public GameObject prefab;

    [Tooltip(
        "The sprite used in the UI to represent this mutation. It should be a square image with a transparent background, and the mutation should be centered in the image.")]
    public Sprite prefabSprite;
    
    public float localScale = 1f;

    [Header("Capabilities Granted")]
    public CreatureCapabilities grantedCapabilities;

    [Header("Stat Modifiers")]
    public int bonusMaxHealth = 0;
    [Range(0f, 100f)] public float damageResistance = 0f; // e.g. 20 = 20% damage reduction
    public float bonusMoveSpeed = 0f;       // eg 2 = 2x faster
    public int bonusAttackDamage = 0;
    public float bonusAttackRange = 0f;       // Tentacles (e.g., 0.5 = 50% longer)
    public float bonusAttackSpeed = 0f;  // Tentacles (e.g., 0.8 = 20% faster)
    public float bonusViewRadius = 0f;       // Antenna (spot enemies from further away)

    [Header("Attack Replacement (Optional)")]
    public bool overridesAttack;              // True for Laser Eye or Fire Breath
    // public AttackType replacementAttackType;  // Melee, RangedLaser, RangedAoEFire
    
    [Header("Extra Description (Optional)")]
    [TextArea(3, 10)] public string extraDescription; // e.g., "This mutation allows the creature to breathe fire, dealing AoE damage to enemies in front of it
    
    // Add inside MutationData.cs:
    public string GetEffectSummary()
    {
        var effects = new System.Collections.Generic.List<string>();

        // 1. Stat Modifiers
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

        // 2. Granted Capabilities (Flags enum)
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

        // 3. Attack Replacement & Extra Description
        if (overridesAttack)
            effects.Add("Replaces Basic Attack");

        if (!string.IsNullOrWhiteSpace(extraDescription))
            effects.Add(extraDescription.Trim());

        return effects.Count > 0 ? string.Join(", ", effects) : "No stat modifiers";
    }
    
}