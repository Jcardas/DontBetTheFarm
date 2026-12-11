using UnityEngine;

/// <summary>
/// Central ScriptableObject asset for team colors, creature/building defaults, economy values, and shared UI settings.
/// Save it as Resources/GameConstants because managers and creature components load it by that resource path.
/// </summary>
[CreateAssetMenu(fileName = "GameConstants", menuName = "Config/GameConstants")]
public class GameConstants : ScriptableObject
{
    private static GameConstants _instance;

    public static GameConstants Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = Resources.Load<GameConstants>("GameConstants");
                if (_instance == null)
                {
                    Debug.LogError("[GameConstants] Failed to load GameConstants from Resources!");
                }
            }

            return _instance;
        }
    }

    public enum Team
    {
        Farm,
        Alien,
        Neutral
    }

    public static bool IsHostile(GameConstants.Team a, GameConstants.Team b)
    {
        if (a == b) return false;

        return (a, b) switch
        {
            // Aliens hunt Players, Friendly Animals, and Livestock
            (Team.Alien, Team.Farm) => true,
            (Team.Alien, Team.Neutral) => true,
            (Team.Farm, Team.Alien) => true,
            (Team.Neutral, Team.Alien) => true,

            // Wildlife/Animals do not hunt Players (unless aggressive)
            (Team.Neutral, Team.Farm) => false,
            (Team.Farm, Team.Neutral) => false,

            _ => false
        };

    }

    /// <summary>
    /// Base movement, health, attack cadence, and faction values for farmers and farm animals.
    /// GameConstants provides separate instances that the derived Creature prefabs copy during Reset.
    /// </summary>
    [System.Serializable]
    public struct CreatureStats
    {
        [Tooltip("Base movement speed assigned to farmers or farm animals during Reset.")]
        [SerializeField] private float speed;
        [Tooltip("Base maximum health assigned to farmers or farm animals during Reset.")]
        [SerializeField] private int maxHealth;
        [Tooltip("Default attacks per second for farmers or farm animals.")]
        [SerializeField] private float attackSpeed;
        [Tooltip("Team assigned to the creature by its Reset method.")]
        [SerializeField] private Team team; // Shows up as a native dropdown menu in the Inspector

        public float Speed => speed;
        public int MaxHealth => maxHealth;
        public float AttackSpeed => attackSpeed;
        public Team Team => team;
    }

    /// <summary>
    /// Base combat, vision, difficulty, and faction values applied to standard alien creatures.
    /// Alien reads this group from the Resources/GameConstants asset when its prefab initializes.
    /// </summary>
    [System.Serializable]
    public struct AlienStats
    {
        [Tooltip("Base movement speed assigned to standard alien creatures.")]
        [SerializeField] private float speed;
        [Tooltip("Base maximum health assigned to standard alien creatures.")]
        [SerializeField] private int maxHealth;
        [Tooltip("Base damage dealt by an alien's default attack.")]
        [SerializeField] private int attackDamage;
        [Tooltip("Default attacks per second for an alien.")]
        [SerializeField] private float attackSpeed;
        [Tooltip("Maximum distance at which an alien attacks a target.")]
        [SerializeField] private float attackRange;
        [Tooltip("Distance from its guard post within which an alien searches for targets.")]
        [SerializeField] private float viewRadius;
        [Tooltip("Base wave difficulty rating for this alien prefab.")]
        [SerializeField, Min(0)] private int difficultyRating;
        [Tooltip("Team assigned to the alien when its stats are applied.")]
        [SerializeField] private Team team;

        public float Speed => speed;
        public int MaxHealth => maxHealth;
        public int AttackDamage => attackDamage;
        public float AttackSpeed => attackSpeed;
        public float AttackRange => attackRange;
        public float ViewRadius => viewRadius;
        public int DifficultyRating => difficultyRating;
        public Team Team => team;
    }

    /// <summary>
    /// Team-specific outline colors consumed by Highlight for selected, hovered, and occluded states.
    /// The colors are grouped into TeamConfig entries on the GameConstants asset.
    /// </summary>
    [System.Serializable]
    public struct TeamColorConfig
    {
        [Tooltip("Outline color used while a unit or building is selected.")]
        public Color selectedColor;
        [Tooltip("Outline color used for the hidden-only creature outline.")]
        public Color hiddenColor;
        [Tooltip("Outline color used while a unit or building is hovered.")]
        public Color hoverColor;
    }

    /// <summary>
    /// Associates one faction with its display name and outline color configuration.
    /// GameConstants searches these entries when Highlight requests a team's visual settings.
    /// </summary>
    [System.Serializable]
    public struct TeamConfig
    {
        [Tooltip("Team represented by this display name and outline color set.")]
        public Team team;
        [Tooltip("Human-readable team name for interfaces that display faction labels.")]
        public string displayName;
        [Tooltip("Outline colors used by Highlight for this team's objects.")]
        public TeamColorConfig teamColorConfig;
    }

    [Header("Global Team Visuals/Settings")] 
    [Tooltip("Team names and outline colors looked up by Highlight.")]
    [SerializeField] private TeamConfig[] teamDefinitions;
    [Tooltip("Outline width used when a creature is visible only through an occluding object.")]
    [SerializeField] private float hiddenOutlineWidth = 2f;
    [Tooltip("Outline width used for hovered and selected objects.")]
    [SerializeField] private float litOutlineWidth = 2f;
    
    public float HiddenOutlineWidth => hiddenOutlineWidth;
    public float LitOutlineWidth => litOutlineWidth;

    [Header("Farmer Settings")] [SerializeField]
    [Tooltip("Base stats copied to farmer prefabs by their Reset method.")]
    private CreatureStats baseFarmerStats;

    [Header("Animal Settings")] [SerializeField]
    [Tooltip("Base stats copied to farm animal prefabs by their Reset method.")]
    private CreatureStats baseAnimalStats;

    [Tooltip("Base Hay cost for breeding an animal before mutation inheritance costs are added.")]
    [SerializeField] private int baseBreedingCost; // Cost in hay to breed animals
    [Tooltip("Hay cost charged to heal or revive a farm animal.")]
    [SerializeField] private int baseHealCost; // Cost in hay to heal animals
    [Tooltip("Fraction of maximum health an animal regenerates over one in-game day, from 0 to 1.")]
    [SerializeField, Range(0f, 1f)] private float animalDaytimeRegenFactor = 0.1f;

    [Header("Alien Settings")] [SerializeField]
    [Tooltip("Base stats copied to standard alien prefabs by Alien.")]
    private AlienStats baseAlienStats;

    public CreatureStats BaseFarmer => baseFarmerStats;
    public CreatureStats BaseAnimal => baseAnimalStats;
    public int BaseBreedingCost => baseBreedingCost;
    public int BaseHealCost => baseHealCost;
    public float AnimalDaytimeRegenFactor => animalDaytimeRegenFactor;
    public AlienStats BaseAlien => baseAlienStats;

    /// <summary>
    /// Default health and placement-cost values for a building type.
    /// Buildable subclasses read these values through their configured-stat property when Reset runs.
    /// </summary>
    [System.Serializable]
    public struct BuildingStats
    {
        [Tooltip("Maximum health for this building type.")]
        [SerializeField] private int maxHealth;
        [Tooltip("Resource amount charged to place this building type.")]
        [SerializeField] private int buildingCost;
        [Tooltip("Resource type charged for placement and returned when refunded.")]
        [SerializeField] private ResourceType resourceType;

        public int MaxHealth => maxHealth;
        public int BuildingCost => buildingCost;
        public ResourceType ResourceType => resourceType;

    }

    [Header("Building Settings")] [SerializeField]
    [Tooltip("Configured building-count limit for the game rules.")]
    private int MaxNumberOfBuildings;

    [Tooltip("Default health and cost values for generic Buildable prefabs.")]
    [SerializeField] private BuildingStats baseBuildingStats;

    public BuildingStats BaseBuilding => baseBuildingStats;

    [Header("Barn Settings")]
    [Tooltip("Maximum health assigned to the barn building.")]
    [SerializeField] private int barnMaxHealth = 100;

    public int BarnMaxHealth => barnMaxHealth;

    [Header("Animal Pen Settings")] [SerializeField]
    [Tooltip("Maximum number of animals an AnimalPen can hold.")]
    private int maxAnimalsInPen;

    [Tooltip("Default health and cost values for animal pen prefabs.")]
    [SerializeField] private BuildingStats baseAnimalPenStats;

    public BuildingStats BaseAnimalPen => baseAnimalPenStats;
    public int MaxAnimalsInPen => maxAnimalsInPen;

    [Header("Wheat Field Settings")] [SerializeField]
    [Tooltip("Default health and cost values for wheat field prefabs.")]
    private BuildingStats baseWheatFieldStats;

    public BuildingStats BaseWheatField => baseWheatFieldStats;

    [Tooltip("Hay deposited when one mature wheat crop is harvested.")]
    [SerializeField] private int wheatPerHarvest = 5;

    public int WheatPerHarvest => wheatPerHarvest;

    [Header("Tree Settings")]
    [Tooltip("Wood stored by each ResourceNode before it becomes empty.")]
    [SerializeField] private int treeWoodAmount = 20;
    [Tooltip("Seconds before an empty ResourceNode regrows to full stock.")]
    [SerializeField] private float treeRegrowSeconds = 30f;

    public int TreeWoodAmount => treeWoodAmount;
    public float TreeRegrowSeconds => treeRegrowSeconds;
    
    /// <summary>
    /// Returns the TeamColorConfig for the specified team.
    /// If no configuration is found, a warning is logged and
    /// a default value is returned.
    /// </summary>
    /// <param name="team"></param>
    /// <returns></returns>
    public TeamColorConfig GetTeamColors(Team team)
    {
        if (teamDefinitions != null)
        {
            for (int i = 0; i < teamDefinitions.Length; i++)
            {
                if (teamDefinitions[i].team == team)
                    return teamDefinitions[i].teamColorConfig;
            }
        }

        Debug.LogWarning($"[GameConstants] No TeamConfig found for team: {team}");
        return default;
    }
    
    // Default Sprite / icon for a creature or building that doesn't have a specific sprite assigned.
    [Header("Default Sprite")]
    [Tooltip("Fallback icon used when a creature or building does not have a specific sprite.")]
    [SerializeField] private Sprite defaultSprite;
    
    public Sprite DefaultSprite => defaultSprite;

}