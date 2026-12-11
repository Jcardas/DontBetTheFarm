using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Builds the main-menu mutation slot view from UI Toolkit templates.
/// Assign the menu UIDocument and both slot templates; each created slot is wired to a MutationSlotController.
/// </summary>
public class MutationMenuManager : MonoBehaviour
{
    [Header("UI References")]
    [Tooltip("UI Toolkit document containing the slot-container element.")]
    [SerializeField] private UIDocument menuDocument;
    [Tooltip("UXML template instantiated once for each mutation slot.")]
    [SerializeField] private VisualTreeAsset slotTemplate;
    [Tooltip("UXML template used to display a mutation equipped in a slot.")]
    [SerializeField] private VisualTreeAsset filledMutationTemplate;

    private void Start()
    {
        VisualElement root = menuDocument.rootVisualElement;
        VisualElement container = root.Q<VisualElement>("slot-container");

        if (container == null)
        {
            Debug.LogError("Could not find 'slot-container' in the main menu UXML.");
            return;
        }

        // Animal Mutation Slots
        MutationSlotType[] slotsToSpawn = {
            MutationSlotType.Head,
            MutationSlotType.Back,
            MutationSlotType.Limbs,
            MutationSlotType.Tail
        };

        // Loop through and build the UI
        foreach (var slotType in slotsToSpawn)
        {
            VisualElement newSlotUI = slotTemplate.Instantiate();
            container.Add(newSlotUI);

            MutationSlotController slotController = new MutationSlotController(newSlotUI, filledMutationTemplate);
        }
    }
}