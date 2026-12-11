using UnityEngine;
using System.Collections;

// The team's agreed attack order, first to last.
public enum TargetTier { Animal, Farmer, Pen, Field, OtherBuilding, Farmhouse }

/// <summary>
/// Hostile Creature variant that prioritizes nearby farm targets and marches on buildings when none are in view.
/// Its target search uses CreatureManager, BuildingManager, and the shared Reach collider-distance helpers.
/// </summary>
public class Alien : Creature
{
    public static TargetTier TierOf(IDamageable target) => target switch
    {
        Animal => TargetTier.Animal,
        Farmer => TargetTier.Farmer,
        AnimalPen => TargetTier.Pen,
        WheatField => TargetTier.Field,
        Barn => TargetTier.Farmhouse, // the farmhouse is the research barn
        _ => TargetTier.OtherBuilding,
    };

    // Lowest tier near the guard post first, nearest within a tier. With nothing in range it marches on the nearest building,
    // then on the farmhouse, then on the farmer once the farmhouse is knocked down, then on whatever is left.
    public override IDamageable FindTarget(Vector3 guardPost) => FindTargetFor(this, guardPost);

    public static IDamageable FindTargetFor(Creature creature, Vector3 guardPost)
    {
        if (creature == null) return null;

        IDamageable best = null, nearestBuilding = null, farmer = null, farmhouse = null;
        TargetTier bestTier = default;
        float bestGap = float.MaxValue, buildingGap = float.MaxValue;
        bool barnDown = false;

        void Consider(IDamageable target)
        {
            if (target is Barn && target.Down) barnDown = true;
            if (target.Body == null || target.Down) return;
            // A melee alien can't reach a flyer in the air, so it carries on with its march instead of stopping under it.
            bool canTargetAirborne = creature is Farmer || creature is RangedAnimal ||
                                     creature.HasCapability(CreatureCapabilities.IsRangedAttacker) ||
                                     creature.HasCapability(CreatureCapabilities.CanFly);
            if (target is Creature { IsAirborne: true } && !canTargetAirborne) return;
            if (target is Farmer) farmer = target;
            if (target is Barn) farmhouse = target;
            float gap = Reach.Gap(creature.transform.position, target.Body);
            if (target is Buildable && target is not Barn && gap < buildingGap)
            {
                nearestBuilding = target;
                buildingGap = gap;
            }

            if (Reach.Gap(guardPost, target.Body) > creature.CalculatedViewRadius) return;
            TargetTier tier = TierOf(target);
            if (best != null && (tier > bestTier || tier == bestTier && gap >= bestGap)) return;
            best = target;
            bestTier = tier;
            bestGap = gap;
        }

        if (CreatureManager.Instance != null)
            foreach (Creature enemy in CreatureManager.Instance.GetEnemies(creature.Team)) Consider(enemy);
        if (BuildingManager.Instance != null)
            foreach (Buildable building in BuildingManager.Instance.Buildings)
                if (building != null) Consider(building);

        IDamageable march = nearestBuilding ?? farmhouse ?? (barnDown && farmer != null ? farmer : null);
        if (best != null || march == null) return best;

        // The post moves with the march, so whatever the alien passes on the way counts as in range.
        creature.CreatureBrain.SetGuardPost(creature.transform.position);
        return march;
    }

    protected override void Reset()
    {
        base.Reset();
        ApplyConfiguredStats();
    }

    protected override void Awake()
    {
        ApplyConfiguredStats();
        base.Awake();
    }

    private void ApplyConfiguredStats()
    {
        GameConstants.AlienStats stats = GameConstants.Instance.BaseAlien;
        maxHealth = stats.MaxHealth;
        moveSpeed = stats.Speed;
        attackDamage = stats.AttackDamage;
        attackSpeed = stats.AttackSpeed;
        attackRange = stats.AttackRange;
        viewRadius = stats.ViewRadius;
        baseDifficultyRating = stats.DifficultyRating;
        team = stats.Team;
    }
    
    protected override void HandleZeroHealth()
    {
        // Aliens die when their health reaches zero. The body stays, but the base stops it blocking anyone.
        base.HandleZeroHealth();
        TutorialManager.NotifyAlienDefeated();
        Die();
    }

    protected virtual void Die()
    {
        
    }

}
