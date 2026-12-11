using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

/// <summary>
/// Toggles the build panel and forwards field, pen, and demolition button requests to BuildingManager.
/// Assign its panel, labels, buildable prefabs, and optional button references on the gameplay HUD.
/// </summary>
public class BuildMenu : MonoBehaviour
{
    [Header("UI Elements")]
    [Tooltip("Root build panel shown while the player chooses a structure.")]
    public GameObject buildMenu;
    [Tooltip("Label on the button that opens or closes the build panel.")]
    public TMP_Text buildButtonText;
    [Tooltip("Label updated to show whether demolition is active or can be started.")]
    public TMP_Text demolishButtonText;

    [Header("Optional Direct References (Auto-Found if Left Empty)")]
    [Tooltip("Optional build-field Button; otherwise the component searches for BuildFieldButton.")]
    [SerializeField] private Button buildFieldButton;
    [Tooltip("Optional build-pen Button; otherwise the component searches for BuildPenButton.")]
    [SerializeField] private Button buildPenButton;
    [Tooltip("Optional demolish Button; otherwise the component searches for DemolishButton.")]
    [SerializeField] private Button demolishButton;

    [Header("Prefabs for buttons")]
    [Tooltip("Wheat field prefab requested by the build-field button.")]
    [SerializeField] private Buildable fieldPrefab;
    [Tooltip("Animal pen prefab requested by the build-pen button.")]
    [SerializeField] private Buildable penPrefab;

    private BuildingManager _buildingManager;
    private int _lastDemolishClickFrame = -1;

    private BuildingManager ResolveBuildingManager()
    {
        if (_buildingManager == null)
            _buildingManager = BuildingManager.Instance != null
                ? BuildingManager.Instance
                : FindAnyObjectByType<BuildingManager>();
        return _buildingManager;
    }

    private void OnEnable()
    {
        ResolveBuildingManager();
        BindButtons();
    }

    private void Start()
    {
        ResolveBuildingManager();
        BindButtons();

        if (buildMenu != null)
            buildMenu.SetActive(false);

        if (buildButtonText != null)
            buildButtonText.text = "+ Build";

        UpdateDemolishButtonLabel(false);
        UpdateBuildCostLabels();
    }

    private void Update()
    {
        if (UnityEngine.InputSystem.Keyboard.current != null &&
            UnityEngine.InputSystem.Keyboard.current.bKey.wasPressedThisFrame)
        {
            ToggleBuildMenu();
        }

        var manager = ResolveBuildingManager();
        if (manager != null)
        {
            UpdateDemolishButtonLabel(manager.IsDemolishing);
        }
    }

    private void BindButtons()
    {
        ResolveBuildingManager();

        if (buildButtonText == null)
        {
            Button buildBtn = FindButtonByName("BuildButton");
            if (buildBtn != null)
                buildButtonText = buildBtn.GetComponentInChildren<TMP_Text>(true);
        }

        if (buildFieldButton == null)
            buildFieldButton = FindButtonByName("BuildFieldButton");

        if (buildPenButton == null)
            buildPenButton = FindButtonByName("BuildPenButton");

        if (demolishButton == null)
            demolishButton = FindButtonByName("DemolishButton");

        if (demolishButton != null && demolishButtonText == null)
            demolishButtonText = demolishButton.GetComponentInChildren<TMP_Text>(true);

        if (buildFieldButton != null)
        {
            buildFieldButton.onClick.RemoveAllListeners();
            buildFieldButton.onClick.AddListener(() =>
            {
                var manager = ResolveBuildingManager();
                if (manager != null) manager.StartBuilding(fieldPrefab);
                CloseBuildMenu();
                ClearUISelection();
            });
        }

        if (buildPenButton != null)
        {
            buildPenButton.onClick.RemoveAllListeners();
            buildPenButton.onClick.AddListener(() =>
            {
                var manager = ResolveBuildingManager();
                if (manager != null) manager.StartBuilding(penPrefab);
                CloseBuildMenu();
                ClearUISelection();
            });
        }

        if (demolishButton != null)
        {
            var nav = demolishButton.navigation;
            nav.mode = Navigation.Mode.None;
            demolishButton.navigation = nav;

            demolishButton.onClick.RemoveAllListeners();
            demolishButton.onClick.AddListener(OnDemolishClicked);
        }

    }

    private void UpdateBuildCostLabels()
    {
        SetBuildCostLabel(buildFieldButton, fieldPrefab);
        SetBuildCostLabel(buildPenButton, penPrefab);
    }

    private static void SetBuildCostLabel(Button button, Buildable prefab)
    {
        if (button == null || prefab == null) return;

        TMP_Text costText = button.GetComponentsInChildren<TMP_Text>(true)
            .FirstOrDefault(text => text.gameObject.name == "CostText");
        if (costText == null) return;

        var (resource, amount) = prefab.CostAndResource;
        costText.fontSize = 20f;
        RectTransform costRect = costText.rectTransform;
        costRect.sizeDelta = new Vector2(95f, Mathf.Max(costRect.sizeDelta.y, 32f));
        costText.spriteAsset = ResourceManager.ResourceIconAsset;
        costText.text = $"{amount}<space=0.6em><sprite=\"ResourceIcons\" name=\"{resource}\">";
    }

    public void OnDemolishClicked()
    {
        if (Time.frameCount == _lastDemolishClickFrame)
            return;

        _lastDemolishClickFrame = Time.frameCount;

        CloseBuildMenu();
        var manager = ResolveBuildingManager();
        if (manager != null)
        {
            manager.ToggleDemolishMode();
            UpdateDemolishButtonLabel(manager.IsDemolishing);
        }
        ClearUISelection();
    }

    private static void ClearUISelection()
    {
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    private Button FindButtonByName(string objectName)
    {
        foreach (Button btn in GetComponentsInChildren<Button>(true))
        {
            if (btn.gameObject.name == objectName)
                return btn;
        }
        return null;
    }

    private void UpdateDemolishButtonLabel(bool isDemolishing)
    {
        string targetLabel = isDemolishing ? "× Cancel" : "- Demolish";
        if (demolishButtonText != null)
            demolishButtonText.text = targetLabel;
    }

    public void ToggleBuildMenu()
    {
        if (!TutorialManager.CanUseBuildMenu) return;
        var manager = ResolveBuildingManager();
        if (manager != null && manager.IsDemolishing)
            manager.CancelDemolishMode();

        if (buildMenu == null) return;

        bool isOpen = !buildMenu.activeSelf;
        buildMenu.SetActive(isOpen);
        if (isOpen)
            SoundManager.Instance?.PlayUIOpen();
        else
            SoundManager.Instance?.PlayUIClose();

        if (buildButtonText != null)
            buildButtonText.text = isOpen ? "× Close" : "+ Build";

        ClearUISelection();
    }

    public void CloseBuildMenu()
    {
        if (buildMenu != null && buildMenu.activeSelf)
        {
            buildMenu.SetActive(false);
            SoundManager.Instance?.PlayUIClose();
        }

        if (buildButtonText != null)
            buildButtonText.text = "+ Build";
    }
}