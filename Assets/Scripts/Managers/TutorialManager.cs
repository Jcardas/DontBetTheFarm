using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TMPro;

public enum TutorialStep
{
    // Stage 1: Farmer & Building
    Welcome,
    MoveFarmer,
    GatherWood,
    BuildStructure,

    // Stage 2: Animals & Breeding
    MoveAnimal,
    AssignAnimalToPen,
    OpenViewPenForBreeding,
    HarvestHay,
    BreedAnimals,

    // Stage 3: Combat
    FightFiveAliens,
    OpenViewBarn,

    // Stage 4: Mutation
    UnlockAlienPart,
    OpenViewPenForMutation,
    MutateAnimal,
    Complete
}

/// <summary>
/// Drives the tutorial prompt sequence and gates gameplay actions until each lesson is completed.
/// Add it to the tutorial scene with prompt references; resource, building, combat, and UI systems notify it as milestones occur.
/// </summary>
public class TutorialManager : MonoBehaviour
{
    public static TutorialManager Instance { get; private set; }
    public static bool IsTutorialActive => Instance != null;

    [Header("UI Prompt")]
    [Tooltip("Panel shown while the tutorial presents a step.")]
    [SerializeField] private GameObject promptPanel;
    [Tooltip("Text element updated with the current tutorial instruction.")]
    [SerializeField] private TMP_Text promptText;
    [Tooltip("Full-screen transparent UI element used to block world clicks on the welcome and completion steps.")]
    [SerializeField] private GameObject clickAnywhereBlocker; // Full-screen transparent Image to block world clicks

    [Header("Tutorial Settings")]
    [Tooltip("Number of alien defeats required before the combat lesson completes.")]
    [SerializeField] private int aliensToDefeat = 5;
    [Tooltip("Scene loaded when the player dismisses the completed tutorial.")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    public TutorialStep CurrentStep { get; private set; } = TutorialStep.Welcome;
    private int _aliensDefeatedCount = 0;

    // --- PERMISSION GATES (Main game always gets 'true' when Instance is null) ---
    public static bool CanControlFarmer => !IsTutorialActive || Instance.CurrentStep >= TutorialStep.MoveFarmer;
    public static bool CanSelectTrees => !IsTutorialActive || Instance.CurrentStep >= TutorialStep.GatherWood;
    public static bool CanUseBuildMenu => !IsTutorialActive || Instance.CurrentStep >= TutorialStep.BuildStructure;
    public static bool CanControlAnimals => !IsTutorialActive || Instance.CurrentStep >= TutorialStep.MoveAnimal;
    public static bool CanInteractWithPen => !IsTutorialActive || Instance.CurrentStep >= TutorialStep.AssignAnimalToPen;
    public static bool CanOpenViewPen => !IsTutorialActive || Instance.CurrentStep >= TutorialStep.OpenViewPenForBreeding;
    public static bool CanHarvestWheat => !IsTutorialActive || Instance.CurrentStep >= TutorialStep.HarvestHay;
    public static bool CanInteractWithBarn => !IsTutorialActive || Instance.CurrentStep >= TutorialStep.OpenViewBarn;
    public static bool ZeroAlienDamage => IsTutorialActive && Instance.CurrentStep == TutorialStep.FightFiveAliens;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void OnEnable()
    {
        ResourceManager.OnResourceDeposited += HandleResourceDeposited;
        BuildingManager.OnBuildingPlaced += HandleBuildingPlaced;
    }

    private void OnDisable()
    {
        ResourceManager.OnResourceDeposited -= HandleResourceDeposited;
        BuildingManager.OnBuildingPlaced -= HandleBuildingPlaced;
    }

    private void Start()
    {
        if (TimeManager.Instance != null)
            TimeManager.Instance.timePaused = true;

        EnterStep(TutorialStep.Welcome);
    }

    private void Update()
    {
        if (Mouse.current == null) return;

        // Handle "Click anywhere to proceed" steps
        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (CurrentStep == TutorialStep.Welcome)
            {
                EnterStep(TutorialStep.MoveFarmer);
            }
            else if (CurrentStep == TutorialStep.Complete)
            {
                SceneManager.LoadScene(mainMenuSceneName);
            }
        }
    }

    private void EnterStep(TutorialStep step)
    {
        CurrentStep = step;
        bool blockWorldClicks = (step == TutorialStep.Welcome || step == TutorialStep.Complete);

        if (clickAnywhereBlocker != null)
            clickAnywhereBlocker.SetActive(blockWorldClicks);

        switch (step)
        {
            // --- STAGE 1 ---
            case TutorialStep.Welcome:
                ShowPrompt("Welcome to Don't Bet the Farm, click anywhere to proceed!");
                break;

            case TutorialStep.MoveFarmer:
                ShowPrompt("Let's begin by learning the controls: left click to select your farmer and right click to move!");
                break;

            case TutorialStep.GatherWood:
                ShowPrompt("Great! Let's gather some resources—go to a tree and gather wood!");
                break;

            case TutorialStep.BuildStructure:
                ShowPrompt("Great! Now build a pen or wheat field with the build menu (bottom left)!");
                break;

            // --- STAGE 2 ---
            case TutorialStep.MoveAnimal:
                ShowPrompt("Great! Now select an animal with left click and move with right click!");
                break;

            case TutorialStep.AssignAnimalToPen:
                ShowPrompt("Great! Now assign one to a pen by left clicking an animal and right clicking a pen!");
                break;

            case TutorialStep.OpenViewPenForBreeding:
                ShowPrompt("Great! Now try breeding two animals together! Click \"View Pen\"!");
                break;

            case TutorialStep.HarvestHay:
                ShowPrompt("Looks like you need more hay—go to a wheat field and harvest some hay!");
                break;

            case TutorialStep.BreedAnimals:
                ShowPrompt("Okay, now try to breed the animals!");
                break;

            // --- STAGE 3 ---
            case TutorialStep.FightFiveAliens:
                _aliensDefeatedCount = 0;
                if (TimeManager.Instance != null)
                {
                    TimeManager.Instance.timePaused = false;
                    TimeManager.Instance.ForceNight();
                }
                ShowPrompt($"Oh no, it's night time! Right click your animals and farmer to defeat {aliensToDefeat} aliens (0/{aliensToDefeat}).");
                break;

            case TutorialStep.OpenViewBarn:
                if (TimeManager.Instance != null)
                {
                    TimeManager.Instance.ForceDay();
                    TimeManager.Instance.timePaused = true;
                }
                ShowPrompt("Looks like you defeated the aliens! The UFO in your barn will collect them. Right click the barn and click \"Open Barn\"!");
                break;

            // --- STAGE 4 ---
            case TutorialStep.UnlockAlienPart:
                ShowPrompt("Oh wow, you can harvest some alien parts! Click the icon and click Unlock!");
                break;

            case TutorialStep.OpenViewPenForMutation:
                ShowPrompt("Great! Now let's mutate our animal with this new alien part—click View Pen and go to the Animal tab!");
                break;

            case TutorialStep.MutateAnimal:
                ShowPrompt("Now attach an alien part to the animal and click Mutate!");
                break;

            case TutorialStep.Complete:
                ShowPrompt("Okay, you're done the tutorial! Click anywhere to go back to the main menu.");
                break;
        }
    }

    private void ShowPrompt(string message)
    {
        if (promptPanel != null) promptPanel.SetActive(true);
        if (promptText != null) promptText.text = message;
    }

    // --- EVENT HANDLERS (Wired automatically) ---
    private void HandleResourceDeposited(ResourceType type, int amount)
    {
        if (CurrentStep == TutorialStep.GatherWood && type == ResourceType.Wood && amount > 0)
            EnterStep(TutorialStep.BuildStructure);

        else if (CurrentStep == TutorialStep.HarvestHay && type == ResourceType.Hay && amount > 0)
            EnterStep(TutorialStep.BreedAnimals);
    }

    private void HandleBuildingPlaced(Buildable buildable)
    {
        if (CurrentStep == TutorialStep.BuildStructure)
            EnterStep(TutorialStep.MoveAnimal);
    }

    // --- STATIC NOTIFICATION HOOKS (Call these from your game scripts) ---
    public static void NotifyFarmerMoved()
    {
        if (IsTutorialActive && Instance.CurrentStep == TutorialStep.MoveFarmer)
            Instance.EnterStep(TutorialStep.GatherWood);
    }

    public static void NotifyAnimalMoved()
    {
        if (IsTutorialActive && Instance.CurrentStep == TutorialStep.MoveAnimal)
            Instance.EnterStep(TutorialStep.AssignAnimalToPen);
    }

    public static void NotifyAssignedToPen()
    {
        if (IsTutorialActive && Instance.CurrentStep == TutorialStep.AssignAnimalToPen)
            Instance.EnterStep(TutorialStep.OpenViewPenForBreeding);
    }

    public static void NotifyPenOpened()
    {
        if (!IsTutorialActive) return;

        if (Instance.CurrentStep == TutorialStep.OpenViewPenForBreeding)
            Instance.EnterStep(TutorialStep.HarvestHay);
        else if (Instance.CurrentStep == TutorialStep.OpenViewPenForMutation)
            Instance.EnterStep(TutorialStep.MutateAnimal);
    }

    public static void NotifyAnimalBred()
    {
        if (IsTutorialActive && Instance.CurrentStep == TutorialStep.BreedAnimals)
            Instance.EnterStep(TutorialStep.FightFiveAliens);
    }

    public static void NotifyAlienDefeated()
    {
        if (!IsTutorialActive || Instance.CurrentStep != TutorialStep.FightFiveAliens) return;

        Instance._aliensDefeatedCount++;
        Instance.ShowPrompt($"Oh no, it's night time! Right click your animals and farmer to defeat {Instance.aliensToDefeat} aliens ({Instance._aliensDefeatedCount}/{Instance.aliensToDefeat}).");

        if (Instance._aliensDefeatedCount >= Instance.aliensToDefeat)
            Instance.EnterStep(TutorialStep.OpenViewBarn);
    }

    public static void NotifyBarnOpened()
    {
        if (IsTutorialActive && Instance.CurrentStep == TutorialStep.OpenViewBarn)
            Instance.EnterStep(TutorialStep.UnlockAlienPart);
    }

    public static void NotifyPartUnlocked()
    {
        if (IsTutorialActive && Instance.CurrentStep == TutorialStep.UnlockAlienPart)
            Instance.EnterStep(TutorialStep.OpenViewPenForMutation);
    }

    public static void NotifyAnimalMutated()
    {
        if (IsTutorialActive && Instance.CurrentStep == TutorialStep.MutateAnimal)
            Instance.EnterStep(TutorialStep.Complete);
    }
}