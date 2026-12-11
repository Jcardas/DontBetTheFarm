using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Placeable pen that tracks assigned animals, recalls them at daybreak, and provides breeding and animal-management actions.
/// Configure its capacity, starting animal prefabs, and PenUIController on the pen prefab; Gatherer orders and PenUIController use its roster.
/// </summary>
public class AnimalPen : Buildable, IContextInteractable
{
    private const int MinimumMutationBreedingCost = 10;
    private const int MutationBreedingCostMultiplier = 2;
    private static readonly SlotType[] MutationSlots =
        { SlotType.Head, SlotType.Back, SlotType.Limbs, SlotType.Tail };

    private Animal plannedParentA;
    private Animal plannedParentB;
    private MutationData[] plannedParentAMutations;
    private MutationData[] plannedParentBMutations;
    private readonly Dictionary<SlotType, MutationData> plannedOffspringMutations = new();

    [Tooltip("Mark this pen to spawn its startingAnimals list when play begins.")]
    [SerializeField]
    private bool isStartingPen; // Determines if this pen is a starting pen for the player

    [Tooltip("Animal prefabs spawned into this pen at startup when isStartingPen is enabled.")]
    [SerializeField]
    private List<Animal> startingAnimals = new(); // Animals to spawn if starting pen

    [Tooltip("Maximum number of animals this pen can track or breed.")]
    [SerializeField]
    private int MaxAnimals; // Limit for the maximum number of animals in the pen

    [Tooltip("Runtime roster of animals assigned to this pen; normally maintained by AddAnimal and RemoveAnimal.")]
    [SerializeField]
    private List<Animal> animalsInPen = new(); // Active animals in the pen

    [Header("Context Menu Styling")]
    [Tooltip("Optional icon shown for the pen's breed action.")]
    [SerializeField] private Sprite breedIcon;
    [Tooltip("Optional icon shown for the pen's heal action.")]
    [SerializeField] private Sprite healIcon;
    [Tooltip("Tint applied to available pen action buttons.")]
    [SerializeField] private Color enabledButtonTint = new(0.18f, 0.28f, 0.20f, 1f);
    [Tooltip("Tint applied to unavailable pen action buttons.")]
    [SerializeField] private Color disabledButtonTint = new(0.25f, 0.25f, 0.25f, 0.7f);

    public int Capacity => MaxAnimals;

    public IReadOnlyList<Animal> AnimalsInPen
    {
        get
        {
            PruneGoneAnimals();
            return animalsInPen;
        }
    }

    [Tooltip("Pen UI controller opened by this pen's context actions.")]
    [SerializeField] private PenUIController penMenuController;

    protected override GameConstants.BuildingStats ConfiguredStats =>
        GameConstants.Instance.BaseAnimalPen;

    protected override void Reset()
    {
        base.Reset();

        if (GameConstants.Instance != null)
        {
            MaxAnimals = GameConstants.Instance.MaxAnimalsInPen;
        }

        animalsInPen ??= new List<Animal>(MaxAnimals);
    }

    protected override void Awake()
    {
        base.Awake();
        if (MaxAnimals <= 0 && GameConstants.Instance != null)
        {
            MaxAnimals = GameConstants.Instance.MaxAnimalsInPen;
        }
        animalsInPen ??= new List<Animal>(MaxAnimals);
    }

    bool? wasDay; // last frame's day/night, to spot daybreak

    // At daybreak every animal assigned to this pen walks back to it (playtest: players lost track of them)
    private void Update()
    {
        if (TimeManager.Instance == null) return;
        bool day = TimeManager.Instance.IsDayTime();
        if (day && wasDay == false) RecallAnimals();
        wasDay = day;
    }

    public void RecallAnimals()
    {
        foreach (Animal animal in AnimalsInPen.ToList())
        {
            if (animal == null || animal.Down || !animal.TryGetComponent(out Selectable unit)) continue;
            Order order = Order.ForPen(this);
            if (unit.CanObey(order)) unit.Command(order);
        }
    }

    private void Start()
    {
        if (MaxAnimals <= 0 && GameConstants.Instance != null)
        {
            MaxAnimals = GameConstants.Instance.MaxAnimalsInPen;
        }

        if (!isStartingPen || startingAnimals == null) return;

        foreach (var animalPrefab in startingAnimals.Where(animalPrefab => animalPrefab != null))
        {
            SpawnAnimal(animalPrefab);
        }
    }

    public bool AddAnimal(Animal animal)
    {
        if (animal == null) return false;

        PruneGoneAnimals();

        if (animalsInPen.Contains(animal)) return true;

        if (animalsInPen.Count >= MaxAnimals)
        {
            Debug.LogWarning($"[{name}] No space in the pen to add animal: {animal.name}.");
            return false;
        }

        if (animal.AssignedPen != null && animal.AssignedPen != this)
        {
            animal.AssignedPen.RemoveAnimal(animal);
        }

        animalsInPen.Add(animal);
        animal.AssignedPen = this;
        return true;
    }

    public Vector3 GetDispersalPosition(Animal animal)
    {
        Collider area = GetComponent<Collider>() ?? GetComponentInChildren<Collider>();
        if (!area) return transform.position;

        Bounds bounds = area.bounds;
        float margin = animal != null && animal.TryGetComponent(out UnityEngine.AI.NavMeshAgent agent)
            ? Mathf.Max(0.5f, agent.radius)
            : 0.5f;
        float halfX = Mathf.Max(0f, bounds.extents.x - margin);
        float halfZ = Mathf.Max(0f, bounds.extents.z - margin);
        float spacing = animal != null && animal.TryGetComponent(out UnityEngine.AI.NavMeshAgent animalAgent)
            ? Mathf.Max(1.5f, animalAgent.radius * 2.5f)
            : 1.5f;

        Vector3 best = bounds.center;
        float bestClearance = -1f;
        for (int attempt = 0; attempt < 30; attempt++)
        {
            Vector3 candidate = new(
                bounds.center.x + UnityEngine.Random.Range(-halfX, halfX),
                bounds.center.y,
                bounds.center.z + UnityEngine.Random.Range(-halfZ, halfZ));

            if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, 3f, NavMesh.AllAreas))
                continue;

            Vector3 position = hit.position;
            if (!bounds.Contains(position)) continue;

            float clearance = float.MaxValue;
            foreach (Animal other in animalsInPen)
            {
                if (other == null || other == animal || !other.isActiveAndEnabled) continue;
                float distance = Vector2.Distance(
                    new Vector2(position.x, position.z),
                    new Vector2(other.transform.position.x, other.transform.position.z));
                clearance = Mathf.Min(clearance, distance);
            }

            if (clearance >= spacing) return position;
            if (clearance > bestClearance)
            {
                bestClearance = clearance;
                best = position;
            }
        }

        return best;
    }

    public void RemoveAnimal(Animal animal)
    {
        if (animalsInPen.Remove(animal) && animal != null && animal.AssignedPen == this)
        {
            animal.AssignedPen = null;
        }
    }

    public void RemoveAnimalCompletely(Animal animal)
    {
        if (animal == null || !animalsInPen.Contains(animal)) return;

        RemoveAnimal(animal);
        WaveManager.Instance?.UnregisterEnemy(animal);
        animal.gameObject.SetActive(false);
        Destroy(animal.gameObject);
    }

    private void SpawnAnimal(Animal animalPrefab)
    {
        if (animalPrefab == null)
        {
            Debug.LogWarning($"[{name}] Cannot spawn a null FarmAnimal prefab.");
            return;
        }

        PruneGoneAnimals();

        if (animalsInPen.Count >= MaxAnimals)
        {
            Debug.LogWarning($"[{name}] No space in the pen to spawn a new animal.");
            return;
        }

        Collider penArea = GetComponent<Collider>() ?? GetComponentInChildren<Collider>();
        if (!penArea) return;

        Bounds localBounds = penArea.bounds;
        float halfX = localBounds.extents.x - 1f;
        float halfZ = localBounds.extents.z - 1f;
        if (halfX <= 0f || halfZ <= 0f) return;

        Animal[] nearbyAnimals = FindObjectsByType<Animal>(FindObjectsSortMode.None);
        Vector3 spawnPosition = localBounds.center;
        Quaternion spawnRotation = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f);
        bool positionFound;
        int attempts = 0;

        do
        {
            spawnPosition = new Vector3(
                localBounds.center.x + UnityEngine.Random.Range(-halfX, halfX),
                transform.position.y,
                localBounds.center.z + UnityEngine.Random.Range(-halfZ, halfZ)
            );
            spawnRotation = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f);

            positionFound = true;
            foreach (var existingAnimal in nearbyAnimals)
            {
                if (existingAnimal != null && existingAnimal.gameObject.activeInHierarchy &&
                    Vector2.Distance(new Vector2(spawnPosition.x, spawnPosition.z),
                                     new Vector2(existingAnimal.transform.position.x, existingAnimal.transform.position.z)) < 1.5f)
                {
                    positionFound = false;
                    break;
                }
            }
            attempts++;
        } while (!positionFound && attempts < 25);

        if (!positionFound) return;

        Animal prefabAsset = ResolveAnimalPrefab(animalPrefab);
        if (prefabAsset == null)
        {
            Debug.LogWarning($"[{name}] Could not resolve a prefab asset for '{animalPrefab.name}'.");
            return;
        }

        bool isAsset = !prefabAsset.gameObject.scene.IsValid();
        Animal newAnimal = Instantiate(prefabAsset, spawnPosition, spawnRotation, CreatureManager.AnimalContainer);
        if (isAsset)
        {
            newAnimal.SourcePrefab = prefabAsset;
        }
        else
        {
            // Cloned from a live scene parent: restore full HP and strip parent's equipped mutations before inheriting
            newAnimal.HealToFull();
            if (newAnimal.TryGetComponent<CreatureMutator>(out var clonedMut))
            {
                foreach (SlotType slot in new[] { SlotType.Head, SlotType.Back, SlotType.Limbs, SlotType.Tail })
                    clonedMut.UnequipMutation(slot);
            }
        }

        AddAnimal(newAnimal);
    }

    private Animal ResolveAnimalPrefab(Animal source)
    {
        if (source == null) return null;
        if (!source.gameObject.scene.IsValid()) return source;
        if (source.SourcePrefab != null && !source.SourcePrefab.gameObject.scene.IsValid())
            return source.SourcePrefab;

        string species = GetSpeciesKey(source);

        // Check startingAnimals on this pen and all other pens
        foreach (var pen in FindObjectsByType<AnimalPen>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (pen.startingAnimals == null) continue;
            foreach (var candidate in pen.startingAnimals)
            {
                if (candidate != null && !candidate.gameObject.scene.IsValid() && GetSpeciesKey(candidate) == species)
                    return candidate;
            }
        }

        // Check all loaded Animal prefab assets in memory (e.g., referenced by GameConstants, spawners, etc.)
        foreach (var candidate in Resources.FindObjectsOfTypeAll<Animal>())
        {
            if (candidate != null && !candidate.gameObject.scene.IsValid() && GetSpeciesKey(candidate) == species)
                return candidate;
        }

        // Fallback to the live parent instance (safe now that Highlight.Show() null-guards outline)
        return source;
    }

    public int CalculateBreedingCost(Animal parentA, Animal parentB)
    {
        if (parentA == null && parentB == null) return 0;

        int baseCost = parentA != null
            ? parentA.BreedingCost
            : parentB.BreedingCost;

        if (parentA == null || parentB == null)
            return Mathf.Max(0, baseCost);

        EnsureOffspringMutationPlan(parentA, parentB);
        int mutationCost = 0;
        foreach (SlotType slot in MutationSlots)
        {
            if (plannedOffspringMutations.TryGetValue(slot, out MutationData mutation) && mutation != null)
            {
                mutationCost += Mathf.Max(
                    MinimumMutationBreedingCost,
                    mutation.mutationCost * MutationBreedingCostMultiplier);
            }
        }

        return Mathf.Max(0, baseCost + mutationCost);
    }

    private void EnsureOffspringMutationPlan(Animal parentA, Animal parentB)
    {
        MutationData[] mutationsA = GetEquippedMutations(parentA);
        MutationData[] mutationsB = GetEquippedMutations(parentB);

        if (plannedParentA == parentA && plannedParentB == parentB &&
            SameMutations(plannedParentAMutations, mutationsA) &&
            SameMutations(plannedParentBMutations, mutationsB))
            return;

        plannedParentA = parentA;
        plannedParentB = parentB;
        plannedParentAMutations = mutationsA;
        plannedParentBMutations = mutationsB;
        plannedOffspringMutations.Clear();

        for (int i = 0; i < MutationSlots.Length; i++)
        {
            MutationData fromA = mutationsA[i];
            MutationData fromB = mutationsB[i];
            MutationData inherited = fromA == fromB
                ? fromA
                : UnityEngine.Random.value < 0.5f ? (fromA ?? fromB) : (fromB ?? fromA);
            plannedOffspringMutations[MutationSlots[i]] = inherited;
        }
    }

    private static MutationData[] GetEquippedMutations(Animal animal)
    {
        MutationData[] mutations = new MutationData[MutationSlots.Length];
        if (animal != null && animal.TryGetComponent(out CreatureMutator mutator))
        {
            for (int i = 0; i < MutationSlots.Length; i++)
                mutations[i] = mutator.GetEquippedMutation(MutationSlots[i]);
        }
        return mutations;
    }

    private static bool SameMutations(MutationData[] first, MutationData[] second)
    {
        if (first == null || second == null || first.Length != second.Length) return false;
        for (int i = 0; i < first.Length; i++)
            if (first[i] != second[i]) return false;
        return true;
    }

    public bool CanBreedPair(Animal parentA, Animal parentB, out int hayCost)
    {
        hayCost = CalculateBreedingCost(parentA, parentB);
        PruneGoneAnimals();

        if (parentA == null || parentB == null || parentA == parentB) return false;
        if (parentA.Down || parentB.Down) return false;
        if (animalsInPen.Count >= MaxAnimals) return false;
        if (GetSpeciesKey(parentA) != GetSpeciesKey(parentB)) return false;
        if (ResolveAnimalPrefab(parentA) == null) return false;

        return ResourceManager.Count(ResourceType.Hay) >= hayCost;
    }

    public Animal BreedPair(Animal parentA, Animal parentB)
    {
        if (!CanBreedPair(parentA, parentB, out int hayCost)) return null;

        Animal breedTemplate = ResolveAnimalPrefab(parentA);
        if (breedTemplate == null) return null;

        // Spawn first BEFORE spending Hay so a failed spawn position check never wastes Hay
        int beforeCount = animalsInPen.Count;
        SpawnAnimal(breedTemplate);

        if (animalsInPen.Count > beforeCount)
        {
            TryConsumeHay(hayCost);
            Animal offspring = animalsInPen[^1];

            if (offspring.TryGetComponent<CreatureMutator>(out var childMutator))
            {
                foreach (SlotType slot in MutationSlots)
                {
                    if (plannedOffspringMutations.TryGetValue(slot, out MutationData inherited) && inherited != null)
                        childMutator.EquipMutation(inherited, slot);
                }
            }
            ClearOffspringMutationPlan();
            TutorialManager.NotifyAnimalBred();

            return offspring;
        }

        return null;
    }

    private void ClearOffspringMutationPlan()
    {
        plannedParentA = null;
        plannedParentB = null;
        plannedParentAMutations = null;
        plannedParentBMutations = null;
        plannedOffspringMutations.Clear();
    }

    private static bool IsAnimalInjured(Animal animal) => animal.CurrentHealth < animal.CalculatedMaxHealth;

    public bool TryHealSingleAnimal(Animal animal)
    {
        if (animal == null || !IsAnimalInjured(animal)) return false;
        if (!TryConsumeHay(animal.HealCost)) return false;

        HealAnimal(animal);
        return true;
    }

    private void BreedAnimals()
    {
        PruneGoneAnimals();

        if (animalsInPen.Count >= MaxAnimals)
        {
            Debug.LogWarning($"[{name}] No space in pen to breed ({animalsInPen.Count}/{MaxAnimals}).");
            return;
        }

        if (!TryGetBreedableAnimal(out Animal parentTemplate))
        {
            Debug.LogWarning($"[{name}] Need at least 2 animals of the same species to breed.");
            return;
        }

        var aliveAnimals =
            animalsInPen.Where(a =>
                a != null && !a.Down && GetSpeciesKey(a) == GetSpeciesKey(parentTemplate)).ToList();

        if (aliveAnimals.Count < 2) return;

        int hayCost = parentTemplate.BreedingCost;
        if (!TryConsumeHay(hayCost))
        {
            Debug.LogWarning($"[{name}] Insufficient Hay. Requires: {hayCost}.");
            return;
        }

        SpawnAnimal(parentTemplate);
    }

    private void HealAllAnimals()
    {
        PruneGoneAnimals();

        List<Animal> injuredAnimals = GetInjuredAnimals();
        if (injuredAnimals.Count == 0)
        {
            return;
        }

        int totalHayCost = CalculateHealingHayCost(injuredAnimals);

        if (!TryConsumeHay(totalHayCost))
        {
            return;
        }

        foreach (Animal animal in injuredAnimals)
        {
            HealAnimal(animal);
        }
    }

    private List<Animal> GetInjuredAnimals()
    {
        var injured = new List<Animal>();
        foreach (Animal animal in animalsInPen)
        {
            if (animal != null && IsAnimalInjured(animal))
            {
                injured.Add(animal);
            }
        }
        return injured;
    }

    private static void HealAnimal(Animal animal) => animal.HealToFull();

    private static int CalculateHealingHayCost(List<Animal> injuredAnimals)
    {
        return injuredAnimals.Sum(animal => animal.HealCost);
    }

    private bool TryGetBreedableAnimal(out Animal breedableTemplate)
    {
        var speciesCounts = new Dictionary<string, (int count, Animal template)>();

        foreach (Animal animal in animalsInPen)
        {
            if (animal == null) continue;

            string key = GetSpeciesKey(animal);

            if (speciesCounts.TryGetValue(key, out var entry))
            {
                entry.count++;
                speciesCounts[key] = entry;

                if (entry.count >= 2)
                {
                    breedableTemplate = entry.template;
                    return true;
                }
            }
            else
            {
                speciesCounts[key] = (1, animal);
            }
        }

        breedableTemplate = null;
        return false;
    }

    private static string GetSpeciesKey(Animal animal)
    {
        if (animal == null) return string.Empty;
        string creatureName = animal.GetCreatureName();
        return !string.IsNullOrWhiteSpace(creatureName)
            ? creatureName.Trim()
            : animal.name.Replace("(Clone)", string.Empty).Trim();
    }

    private static bool TryConsumeHay(int hayCost)
    {
        return ResourceManager.Spend(ResourceType.Hay, hayCost);
    }

    private void PruneGoneAnimals()
    {
        for (int i = animalsInPen.Count - 1; i >= 0; i--)
        {
            Animal a = animalsInPen[i];
            if (a == null || !a.isActiveAndEnabled || a.Team != GameConstants.Team.Farm || UFO.Abducted.Contains(a))
            {
                if (a != null && a.AssignedPen == this)
                    a.AssignedPen = null;

                animalsInPen.RemoveAt(i);
            }
        }
    }

    public void OpenPenMenu()
    {
        if (!TutorialManager.CanOpenViewPen) return;
        ContextMenuEventBus.RequestClose();

        if (penMenuController == null)
            penMenuController = FindAnyObjectByType<PenUIController>(FindObjectsInactive.Include);

        if (penMenuController != null)
        {
            penMenuController.OpenMenu(this);
            TutorialManager.NotifyPenOpened();
        }
        else
        {
            Debug.LogWarning("[AnimalPen] PenUIController not found in scene!");
        }
    }

    private void AssignSelectedAnimal()
    {
        PruneGoneAnimals();

        var selectedUnits = Selectable.All
            .Where(s => s.Selected && s.TryGetComponent<Animal>(out _))
            .ToList();

        if (selectedUnits.Count == 0) return;

        int remainingSpace = Mathf.Max(0, MaxAnimals - animalsInPen.Count);
        int newAnimalsCount = selectedUnits.Count(u => !animalsInPen.Contains(u.GetComponent<Animal>()));
        if (newAnimalsCount > remainingSpace) return;

        foreach (Selectable unit in selectedUnits)
        {
            if (unit.TryGetComponent<Animal>(out Animal animal) && AddAnimal(animal))
            {
                unit.Command(Order.ForPen(this));
            }
        }
        TutorialManager.NotifyAssignedToPen();
    }

    #region IContextInteractable Implementation

    public IReadOnlyList<ContextActionData> GetContextActions()
    {
        if (!TutorialManager.CanInteractWithPen) return Array.Empty<ContextActionData>();

        PruneGoneAnimals();

        var selectedAnimals = Selectable.All
            .Where(s => s.Selected && s.TryGetComponent<Animal>(out _))
            .Select(s => s.GetComponent<Animal>())
            .ToList();

        // No animals selected: open the Pen UI directly without showing a context menu
        if (selectedAnimals.Count == 0)
        {
            OpenPenMenu();
            return Array.Empty<ContextActionData>();
        }

        var actions = new List<ContextActionData>
        {
            new ContextActionData("View Pen", OpenPenMenu, buttonTint: enabledButtonTint)
        };

        int remainingSpace = Mathf.Max(0, MaxAnimals - animalsInPen.Count);
        int newAnimalsCount = selectedAnimals.Count(a => !animalsInPen.Contains(a));

        if (newAnimalsCount > remainingSpace)
        {
            string overflowLabel = remainingSpace == 0
                ? $"Pen is full ({animalsInPen.Count}/{MaxAnimals})"
                : $"Too many animals selected ({newAnimalsCount} > {remainingSpace} free)";

            actions.Add(new ContextActionData(
                label: overflowLabel,
                onExecute: null,
                textColor: new Color(0.75f, 0.75f, 0.75f, 1f),
                buttonTint: disabledButtonTint
            ));
        }
        else
        {
            string animalName = selectedAnimals.Count == 1
                ? GetSpeciesKey(selectedAnimals[0])
                : $"{selectedAnimals.Count} Animals";

            string assignLabel = $"Assign {animalName} to pen ({animalsInPen.Count}/{MaxAnimals})";
            actions.Add(new ContextActionData(
                label: assignLabel,
                onExecute: AssignSelectedAnimal,
                buttonTint: enabledButtonTint
            ));
        }

        return actions;
    }

    #endregion
}