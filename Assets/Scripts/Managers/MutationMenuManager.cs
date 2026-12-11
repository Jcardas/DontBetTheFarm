using UnityEngine;
using UnityEngine.UIElements;

public class MutationMenuManager : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private UIDocument menuDocument;
    [SerializeField] private VisualTreeAsset slotTemplate;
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