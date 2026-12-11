using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events; // 1. Add this namespace
using TMPro;
using System;

public class ContextActionButton : MonoBehaviour
{
    [SerializeField] private Button buttonComponent;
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