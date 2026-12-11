using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Player's primary farm unit, combining creature AI, work/revival orders, and the shotgun's ranged attack.
/// Its prefab requires Selectable, Gatherer, and Shotgun components so player orders and combat can be handled together.
/// </summary>
[RequireComponent(typeof(Selectable), typeof(Gatherer), typeof(Shotgun))]
public class Farmer : Creature, IContextInteractable
{
    internal const int ReviveHayCost = 10;

    [Header("Combat")]
    [Tooltip("Backs away when an alien gets closer than this, so he keeps shooting instead of getting swarmed.")]
    [SerializeField] protected float keepAwayRange = 3f;

    private Shotgun shotgun;

    public override float KeepAwayRange => keepAwayRange;

    protected override void Reset()
    {
        // Use global constants for farm animal stats
        maxHealth = GameConstants.Instance.BaseFarmer.MaxHealth;
        moveSpeed = GameConstants.Instance.BaseFarmer.Speed;
        attackSpeed = GameConstants.Instance.BaseFarmer.AttackSpeed;
        team = GameConstants.Instance.BaseFarmer.Team;
    }

    protected override void Awake()
    {
        baseCapabilities |= CreatureCapabilities.CanChopWood | CreatureCapabilities.CanHarvestCrops | CreatureCapabilities.CanRepair | CreatureCapabilities.IsRangedAttacker;
        base.Awake();
        shotgun = GetComponent<Shotgun>();
    }

    // The farmer never melees: his automatic attack is a shotgun blast at any alien inside his attack range.
    // Space (PlayerControls) fires the same gun by hand, out to the gun's full range.
    public override void PerformAttack(IDamageable target)
    {
        if (shotgun == null || target == null) return;
        Vector3 aimPoint = target.Body != null ? target.Body.bounds.center : target.Position;
        shotgun.Fire(aimPoint);
    }

    public IReadOnlyList<ContextActionData> GetContextActions()
    {
        if (!Down) return Array.Empty<ContextActionData>();

        Order reviveOrder = Order.ForReviveFarmer(this);
        Selectable animal = Selectable.All.FirstOrDefault(unit =>
            unit.Selected && unit.Creature is Animal farmAnimal &&
            farmAnimal.Team == GameConstants.Team.Farm && unit.CanObey(reviveOrder));
        bool hasHay = ResourceManager.Count(ResourceType.Hay) >= ReviveHayCost;

        if (animal == null)
        {
            return new[]
            {
                new ContextActionData(
                    label: "Select a farm animal to revive Farmer",
                    onExecute: null,
                    textColor: new Color(0.75f, 0.75f, 0.75f, 1f),
                    buttonTint: new Color(0.25f, 0.25f, 0.25f, 0.7f))
            };
        }

        return new[]
        {
            new ContextActionData(
                label: hasHay
                    ? $"Revive Farmer ({ReviveHayCost} <sprite=\"ResourceIcons\" name=\"Hay\">)"
                    : $"Not enough Hay ({ReviveHayCost} <sprite=\"ResourceIcons\" name=\"Hay\">)",
                onExecute: hasHay ? () => animal.Command(reviveOrder) : null,
                textColor: hasHay ? Color.white : new Color(0.75f, 0.75f, 0.75f, 1f),
                buttonTint: hasHay ? new Color(0.18f, 0.28f, 0.20f, 1f) : new Color(0.25f, 0.25f, 0.25f, 0.7f))
        };
    }
}
