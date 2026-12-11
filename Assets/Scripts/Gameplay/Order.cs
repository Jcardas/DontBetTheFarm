using UnityEngine;

public enum OrderKind { Move, Work, Harvest, Attack, Repair, Pen, Barn, Revive, HealAnimal, Pet, ReviveFarmer }

/// <summary>
/// Immutable description of one player command, including the resolved target or world point.
/// PlayerControls creates it once from the pointer hit, then each Selectable forwards it to its CreatureBrain for unit-specific handling.
/// </summary>
public readonly struct Order
{
    public readonly OrderKind kind;
    public readonly Vector3 point;
    public readonly ResourceNode node;
    public readonly WheatField field;
    public readonly Buildable building;
    public readonly IDamageable enemy;
    public readonly Animal animalToRevive;
    public readonly Animal animalToHeal;
    public readonly Animal animalToPet;
    public readonly Farmer farmerToRevive;

    private Order(
        OrderKind kind,
        Vector3 point,
        ResourceNode node = null,
        WheatField field = null,
        Buildable building = null,
        IDamageable enemy = null,
        Animal animalToRevive = null,
        Animal animalToHeal = null,
        Animal animalToPet = null,
        Farmer farmerToRevive = null)
    {
        this.kind = kind;
        this.point = point;
        this.node = node;
        this.field = field;
        this.building = building;
        this.enemy = enemy;
        this.animalToRevive = animalToRevive;
        this.animalToHeal = animalToHeal;
        this.animalToPet = animalToPet;
        this.farmerToRevive = farmerToRevive;
    }

    public static Order ForRepair(Buildable target) =>
        new(OrderKind.Repair, target.transform.position, building: target);

    public static Order ForPen(AnimalPen target) =>
        new(OrderKind.Pen, target.transform.position, building: target);

    public static Order ForRevive(Animal target) =>
        new(OrderKind.Revive, target.transform.position, animalToRevive: target);

    public static Order ForHealAnimal(Animal target) =>
        new(OrderKind.HealAnimal, target.transform.position, animalToHeal: target);

    public static Order ForPet(Animal target) =>
        new(OrderKind.Pet, target.transform.position, animalToPet: target);

    public static Order ForReviveFarmer(Farmer target) =>
        new(OrderKind.ReviveFarmer, target.transform.position, farmerToRevive: target);

    // `ray` finds a pen or the barn by its whole outline, so a gap in a pen's fence still counts as the pen.
    public static Order From(Ray ray, RaycastHit hit)
    {
        var ufo = hit.collider.GetComponentInParent<UFO>();
        if (ufo != null && ufo.CanBeShotDown && !ufo.Down)
        {
            return new Order(
                OrderKind.Attack,
                ufo.Position,
                enemy: ufo);
        }

        var creature = hit.collider.GetComponentInParent<Creature>();
        if (creature != null)
        {
            if (creature.Team == GameConstants.Team.Alien && !creature.Down)
            {
                return new Order(
                    OrderKind.Attack,
                    creature.transform.position,
                    enemy: creature);
            }

            if (creature is Farmer downedFarmer && downedFarmer.Down)
                return ForReviveFarmer(downedFarmer);

            if (creature is Animal knockedOutAnimal && knockedOutAnimal.Down)
            {
                return ForRevive(knockedOutAnimal);
            }

            if (creature is Animal farmAnimal && farmAnimal.Team == GameConstants.Team.Farm)
                return farmAnimal.CurrentHealth < farmAnimal.CalculatedMaxHealth
                    ? ForHealAnimal(farmAnimal)
                    : ForPet(farmAnimal);
        }

        var field = hit.collider.GetComponentInParent<WheatField>();
        if (field && !field.IsBroken)
            return new Order(OrderKind.Harvest, hit.point, field: field);

        Buildable damaged = hit.collider.GetComponentInParent<Buildable>();
        if (damaged && damaged.NeedsRepair)
            return ForRepair(damaged);

        var node = hit.collider.GetComponentInParent<ResourceNode>();
        if (node != null)
            return new Order(OrderKind.Work, hit.point, node: node);

        var building = MouseTarget.Building(ray, hit);
        if (building is AnimalPen pen && !pen.IsBroken)
            return new Order(OrderKind.Pen, hit.point, building: pen);
        if (building is Barn barn && !barn.Down && !barn.IsBroken)
            return new Order(OrderKind.Barn, barn.Door, building: barn);

        return new Order(OrderKind.Move, hit.point);
    }

    // Solid mesh bounds on the broken visual make broken pens/barns/fields clickable without oversized VFX/plane hitboxes.
    public static Buildable BrokenAt(Ray ray)
    {
        Buildable closest = null;
        float closestDistance = float.MaxValue;

        foreach (Buildable candidate in
            Object.FindObjectsByType<Buildable>(FindObjectsSortMode.None))
        {
            if (!candidate || !candidate.IsBroken) continue;

            Transform searchRoot = candidate.BrokenVisual != null
                ? candidate.BrokenVisual.transform
                : candidate.transform;

            foreach (Renderer renderer in searchRoot.GetComponentsInChildren<Renderer>())
            {
                if (!renderer.enabled || !renderer.gameObject.activeInHierarchy) continue;
                if (renderer is not MeshRenderer && renderer is not SkinnedMeshRenderer) continue;

                Bounds b = renderer.bounds;
                b.Expand(new Vector3(-Mathf.Min(0.8f, b.size.x * 0.15f), 0f, -Mathf.Min(0.8f, b.size.z * 0.15f)));

                if (!b.IntersectRay(ray, out float distance) ||
                    distance >= closestDistance) continue;

                closestDistance = distance;
                closest = candidate;
            }
        }

        return closest;
    }

    public Order Offset(Vector3 by) =>
        new(kind, point + by, node, field, building, enemy, animalToRevive, animalToHeal, animalToPet, farmerToRevive);
}