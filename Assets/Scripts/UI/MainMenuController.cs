using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

/// <summary>
/// Wires main-menu buttons to gameplay, options, tutorial, and application exit actions.
/// Add it beside the menu UIDocument and assign the optional overlays and turntable preview root.
/// </summary>
[RequireComponent(typeof(UIDocument))]
public class MainMenuController : MonoBehaviour
{
    [Header("Scene Navigation")]
    [Tooltip("Name of the main gameplay scene (must be added to Build Profiles / Build Settings).")]
    [SerializeField] private string playButtonSceneToRedirectTo = "Farm";

    [Header("Optional Overlay Panels")]
    [Tooltip("Optional UI Toolkit options document toggled when no OptionsMenuController singleton is present.")]
    [SerializeField] private UIDocument optionsModalDocument;
    [Tooltip("Tutorial slides modal opened by the menu's tutorial button.")]
    [SerializeField] private TutorialModalController tutorialModalController;

    [Header("3D Animal Preview Turntable (Optional)")]
    [Tooltip("Root Transform of the creature displayed by MenuPreviewRenderTexture.")]
    [SerializeField] private Transform previewCreatureRoot;
    [Tooltip("Unscaled degrees per second used to rotate the menu creature preview.")]
    [SerializeField] private float turntableSpeed = 20f;

    private UIDocument menuDocument;
    private Button loadGameButton;
    private Button optionsButton;
    private Button tutorialButton;
    private Button exitButton;

    public event Action OnOptionsRequested;
    public event Action OnTutorialRequested;
    private void Awake()
    {
        menuDocument = GetComponent<UIDocument>();
    }

    private void OnEnable()
    {
        Time.timeScale = 1f;

        if (menuDocument == null || menuDocument.rootVisualElement == null)
        {
            Debug.LogWarning("[MainMenuController] Missing UIDocument or rootVisualElement.");
            return;
        }

        VisualElement root = menuDocument.rootVisualElement;

        loadGameButton = root.Q<Button>("LoadGameButton");
        optionsButton = root.Q<Button>("OptionsButton");
        tutorialButton = root.Q<Button>("TutorialButton");
        exitButton = root.Q<Button>("ExitButton");

        if (loadGameButton != null) loadGameButton.clicked += HandlePlayClicked;
        if (optionsButton != null) optionsButton.clicked += HandleOptionsClicked;
        if (tutorialButton != null) tutorialButton.clicked += HandleTutorialClicked;
        if (exitButton != null) exitButton.clicked += HandleExitClicked;

        SetOverlayVisible(optionsModalDocument, false);
    }

    private void OnDisable()
    {
        if (loadGameButton != null) loadGameButton.clicked -= HandlePlayClicked;
        if (optionsButton != null) optionsButton.clicked -= HandleOptionsClicked;
        if(tutorialButton != null) tutorialButton.clicked -= HandleTutorialClicked;
        if (exitButton != null) exitButton.clicked -= HandleExitClicked;
    }

    private void Update()
    {
        if (previewCreatureRoot != null)
        {
            previewCreatureRoot.Rotate(Vector3.up, turntableSpeed * Time.unscaledDeltaTime, Space.World);
        }
    }

    private void HandlePlayClicked()
    {
        if (string.IsNullOrWhiteSpace(playButtonSceneToRedirectTo))
        {
            Debug.LogError("[MainMenuController] Gameplay Scene Name is empty!");
            return;
        }

        SceneManager.LoadScene(playButtonSceneToRedirectTo);
    }

    private void HandleOptionsClicked()
    {
        if (OptionsMenuController.Instance != null)
        {
            if (OptionsMenuController.Instance.IsOpen) OptionsMenuController.Instance.CloseMenu();
            else OptionsMenuController.Instance.OpenMenu();
        }
        else
        {
            ToggleOverlay(optionsModalDocument);
        }
        OnOptionsRequested?.Invoke();
    }

    // Called when the Tutorial button is clicked
    private void HandleTutorialClicked()
    {
        tutorialModalController.OpenModal();
        OnTutorialRequested?.Invoke();
    }
    
    private void HandleExitClicked()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private static void ToggleOverlay(UIDocument doc)
    {
        if (doc == null || doc.rootVisualElement == null) return;
        bool isCurrentlyVisible = doc.rootVisualElement.style.display != DisplayStyle.None;
        bool isVisible = !isCurrentlyVisible;
        doc.rootVisualElement.style.display = isVisible ? DisplayStyle.Flex : DisplayStyle.None;
        if (isVisible)
            SoundManager.Instance?.PlayUIOpen();
        else
            SoundManager.Instance?.PlayUIClose();
    }

    private static void SetOverlayVisible(UIDocument doc, bool visible)
    {
        if (doc == null || doc.rootVisualElement == null) return;
        doc.rootVisualElement.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
    }
}