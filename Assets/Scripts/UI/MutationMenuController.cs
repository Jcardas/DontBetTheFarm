using UnityEngine;
using UnityEngine.InputSystem;

public class MutationMenuController : MonoBehaviour
{
    [Header("UI References")]
    public GameObject mutationMenuPanel;
    public Transform rightMutationContent;

    [Header("Prefabs")]
    public GameObject mutationCardPrefab;

    void Start()
    {
        mutationMenuPanel.SetActive(true);

        OnSlotSelected(0);
        Canvas.ForceUpdateCanvases();

        mutationMenuPanel.SetActive(false);
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame)
        {
            ToggleMenu();
        }
    }

    public void ToggleMenu()
    {
        bool isActive = !mutationMenuPanel.activeSelf;
        mutationMenuPanel.SetActive(isActive);
        if (isActive)
            SoundManager.Instance?.PlayUIOpen();
        else
            SoundManager.Instance?.PlayUIClose();

        if (isActive)
        {
            OnSlotSelected(0);
            Canvas.ForceUpdateCanvases();
        }
    }

    // The Back Button in UI elements will call this method
    public void CloseMenu()
    {
        if (mutationMenuPanel.activeSelf)
        {
            mutationMenuPanel.SetActive(false);
            SoundManager.Instance?.PlayUIClose();
        }
    }

    // The 4 slot buttons (Head, Arms, Body, Legs) will call this via Unity Events
    public void OnSlotSelected(int slotIndex)
    {
        ClearContainer(rightMutationContent);
        PopulateMutations(slotIndex);

        // Forces the layout to calculate instantly when a tab is clicked
        Canvas.ForceUpdateCanvases();
    }

    private void PopulateMutations(int slotIndex)
    {
        for (int i = 0; i < 15; i++)
        {
            if (mutationCardPrefab != null)
            {
                GameObject newCard = Instantiate(mutationCardPrefab, rightMutationContent, false);
                newCard.name = "MutationCard_" + slotIndex + "_" + i;
            }
        }
    }

    private void ClearContainer(Transform container)
    {
        foreach (Transform child in container)
        {
            Destroy(child.gameObject);
        }
    }
}