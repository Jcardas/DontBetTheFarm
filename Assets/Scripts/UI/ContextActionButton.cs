using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events; // 1. Add this namespace
using TMPro;
using System;

/// <summary>
/// Lightweight uGUI action button used by the world-anchored dynamic context menu.
/// Assign its Button and text references on the prefab; DynamicContextMenuUI supplies the label and callback.
/// </summary>
public class ContextActionButton : MonoBehaviour
{
    [Tooltip("Button that receives the context action callback.")]
    [SerializeField] private Button buttonComponent;
    [Tooltip("TextMeshPro label populated with the action name and resource icon tags.")]
    [SerializeField] private TMP_Text buttonText;

    public void Setup(string textToDisplay, UnityAction onClickAction)
    {
        // Set the dynamic text (supports TMP sprite tags for your resource icons)
        buttonText.text = textToDisplay;
        buttonText.spriteAsset = ResourceManager.ResourceIconAsset;

        // Clear old listeners to prevent double-firing if the button is reused
        buttonComponent.onClick.RemoveAllListeners();

        // Bind the new action from your Barn/Pen/Repair logic
        if (onClickAction != null)
        {
            buttonComponent.onClick.AddListener(onClickAction);
        }
    }
}