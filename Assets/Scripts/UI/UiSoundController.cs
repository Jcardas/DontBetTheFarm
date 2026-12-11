using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using uGUIButton = UnityEngine.UI.Button;

/// <summary>
/// Adds default click sounds to UI Toolkit controls and uGUI buttons as scenes load.
/// Keep one persistent instance in the UI setup and use the optional USS class to suppress sounds on custom-audio controls.
/// </summary>
public class UISoundController : MonoBehaviour
{
    public static UISoundController Instance { get; private set; }

    [Tooltip("Optional USS class name to skip default click sounds on elements that play custom SFX.")]
    [SerializeField] private string silentClassName = "no-default-sfx";

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        BindAllInScene();
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => BindAllInScene();

    public void BindAllInScene()
    {
        // Bind all UI Toolkit UIDocuments (Pen, Barn, MainMenu, GameOver, Options, Tutorial)
        foreach (var doc in FindObjectsByType<UIDocument>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            BindUIDocument(doc);
        }

        // Bind all uGUI Buttons (BuildMenu, HUD buttons)
        foreach (var btn in FindObjectsByType<uGUIButton>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            BindUGUIButton(btn);
        }
    }

    public void BindUIDocument(UIDocument doc)
    {
        if (doc == null || doc.rootVisualElement == null) return;
        var root = doc.rootVisualElement;

        // Avoid duplicate registration
        root.UnregisterCallback<ClickEvent>(OnUIToolkitClick, TrickleDown.TrickleDown);
        root.RegisterCallback<ClickEvent>(OnUIToolkitClick, TrickleDown.TrickleDown);
    }

    private void OnUIToolkitClick(ClickEvent evt)
    {
        if (evt.target is not VisualElement target) return;

        // Walk up the hierarchy to check if a Button or interactive card was clicked
        VisualElement current = target;
        while (current != null)
        {
            if (current.ClassListContains(silentClassName)) return;

            // Standard UI Toolkit Buttons (BackButton, Tabs, MutateButton, etc.)
            if (current is Button btn && btn.enabledInHierarchy)
            {
                SoundManager.Instance?.PlayUIClick();
                return;
            }

            if ((current is Toggle || current is Slider) && current.enabledInHierarchy)
            {
                SoundManager.Instance?.PlayUIClick();
                return;
            }

            // Custom clickable cards (Animal cards in BreedingTab, Mutation icons in Pen/Barn)
            if (current.name == "AnimalCardRoot" || current.ClassListContains("clickable-sfx"))
            {
                if (current.enabledInHierarchy)
                    SoundManager.Instance?.PlayUIClick();
                return;
            }

            current = current.parent;
        }
    }

    public void BindUGUIButton(uGUIButton btn)
    {
        if (btn == null) return;
        // Remove first so re-binding on scene reload never stacks listeners
        btn.onClick.RemoveListener(PlayClickSound);
        btn.onClick.AddListener(PlayClickSound);
    }

    private void PlayClickSound() => SoundManager.Instance?.PlayUIClick();
}
