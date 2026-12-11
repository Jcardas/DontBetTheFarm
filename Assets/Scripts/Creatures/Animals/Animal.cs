using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// A farm animal extends Creature with pen, breeding, healing, and revival behavior while remaining selectable and able to work.
/// Animal variants inherit this component; its context actions connect downed animals to the farmer's Gatherer workflow.
/// </summary>
[RequireComponent(typeof(Selectable), typeof(Gatherer))]
public class Animal : Creature, IContextInteractable
{
    [Header("Prefab Reference")]
    [Tooltip("Prefab reference for the farm animal. This is used for spawning and instantiation.")]
    [SerializeField] protected Animal sourcePrefab;

    [Header("Abducted Animal Modifiers")]
    [Tooltip("Size of the animal's neck. This can be used to adjust the appearance of the mind control collar " +
             "when it is abducted by a UFO and returns as an enemy.")]
    [SerializeField] protected float neckSize = 1f;

    [Tooltip("Hay cost charged when breeding this animal in a pen.")]
    [SerializeField] protected int breedingCost;
    [Tooltip("Hay cost charged when reviving or healing this animal.")]
    [SerializeField] protected int healCost;

    public bool PendingFarmRecruitment { get; private set; }
    private float daytimeRegenRemainder;

    public Animal SourcePrefab
    {
        get => sourcePrefab != null ? sourcePrefab : this;
        set => sourcePrefab = value;
    }

    public float NeckSize => neckSize;

    public int BreedingCost => breedingCost;
    public int HealCost => healCost;

    public AnimalPen AssignedPen { get; set; }

    private void Update()
    {
        if (Down || Team != GameConstants.Team.Farm || TimeManager.Instance == null ||
            !TimeManager.Instance.IsDayTime())
            return;

        float daytimeDuration = TimeManager.Instance.lengthOfHour * TimeManager.HOURS_IN_DAY;
        if (daytimeDuration <= 0f) return;

        if (CurrentHealth >= CalculatedMaxHealth)
        {
            daytimeRegenRemainder = 0f;
            return;
        }

        float healingPerSecond = CalculatedMaxHealth *
                                 Mathf.Max(0f, GameConstants.Instance.AnimalDaytimeRegenFactor) /
                                 daytimeDuration;
        daytimeRegenRemainder += healingPerSecond * Time.deltaTime;
        int healing = Mathf.FloorToInt(daytimeRegenRemainder);
        if (healing <= 0) return;

        daytimeRegenRemainder -= healing;
        HealAmount(healing);
    }

    public override IDamageable FindTarget(Vector3 guardPost) =>
        Team == GameConstants.Team.Alien
            ? Alien.FindTargetFor(this, guardPost)
            : base.FindTarget(guardPost);

    protected override void Reset()
    {
        base.Reset();
        // Use global constants for farm animal stats
        maxHealth = GameConstants.Instance.BaseAnimal.MaxHealth;
        moveSpeed = GameConstants.Instance.BaseAnimal.Speed;
        attackSpeed = GameConstants.Instance.BaseAnimal.AttackSpeed;
        team = GameConstants.Instance.BaseAnimal.Team;
        breedingCost = GameConstants.Instance.BaseBreedingCost;
        healCost = GameConstants.Instance.BaseHealCost;
    }

    protected override void HandleZeroHealth()
    {
        // Animals do not die, they are knocked out. The base turns off its NavMeshAgent so the others walk past it.
        AnimalKnockedOut();
        base.HandleZeroHealth();
    }

    protected override void HandleRevive()
    {
        // When a farm animal is revived, it should be reset to its default state.
        base.HandleRevive();
        if (!PendingFarmRecruitment) return;

        PendingFarmRecruitment = false;
        WaveManager.Instance?.UnregisterEnemy(this);
        SetTeam(GameConstants.Team.Farm);
        if (TryGetComponent(out Selectable selectable))
        {
            selectable.enabled = true;
            selectable.Selected = false;
        }
        CreatureBrain?.Guard(Position);
    }

    public void MarkAsRecruitableEnemy()
    {
        PendingFarmRecruitment = true;
        SetTeam(GameConstants.Team.Alien);
        if (TryGetComponent(out Selectable selectable))
        {
            selectable.Selected = false;
            selectable.enabled = false;
        }
    }

    protected virtual void AnimalKnockedOut()
    {
    }

    public IReadOnlyList<ContextActionData> GetContextActions()
    {
        if (!Down) return Array.Empty<ContextActionData>();

        var farmerSelectable = Selectable.All.FirstOrDefault(s =>
            s.Selected && s.Creature is Farmer f && !f.Down);

        if (farmerSelectable == null)
        {
            return new List<ContextActionData>
            {
                new ContextActionData(
                    label: "Select Farmer to Revive",
                    onExecute: null,
                    textColor: new Color(0.75f, 0.75f, 0.75f, 1f),
                    buttonTint: new Color(0.25f, 0.25f, 0.25f, 0.7f)
                )
            };
        }

        bool hasHay = ResourceManager.Count(ResourceType.Hay) >= healCost;
        return new List<ContextActionData>
        {
            new ContextActionData(
                label: $"Revive {CreatureName} ({healCost} <sprite=\"ResourceIcons\" name=\"Hay\">)",
                onExecute: () =>
                {
                    if (hasHay)
                        farmerSelectable.Command(Order.ForRevive(this));
                    else
                        SoundManager.Instance?.PlayUIInvalid();
                },
                textColor: hasHay ? Color.white : new Color(0.75f, 0.75f, 0.75f, 1f),
                buttonTint: hasHay ? new Color(0.18f, 0.28f, 0.20f, 1f) : new Color(0.25f, 0.25f, 0.25f, 0.7f)
            )
        };
    }
}