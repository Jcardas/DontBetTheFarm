using UnityEngine;
using UnityEngine.UIElements;

public enum MutationSlotType { Head, Back, Limbs, Tail }
public enum MutationSlotState { Locked, Empty, Filled }

/// <summary>
/// Updates one UI Toolkit mutation slot between locked, empty, and filled visual states.
/// MutationMenuManager constructs it from a slot element and supplies the filled-mutation UXML template.
/// </summary>
public class MutationSlotController
{
    private VisualElement _root;
    private VisualElement _iconElement;
    private VisualTreeAsset _filledMutationUxml; // Your UXML template
    private VisualElement _instantiatedFilledUI; // The cloned UXML

    // We now pass the UXML template into the constructor
    public MutationSlotController(VisualElement root, VisualTreeAsset filledMutationUxml)
    {
        _root = root;
        _filledMutationUxml = filledMutationUxml;
        _iconElement = _root.Q<VisualElement>("mutation-icon");
    }

    public void UpdateSlotState(MutationSlotState state, Sprite placeholderSprite)
    {
        if (_iconElement == null) return;

        // Clear out any previously spawned filled UI so they don't stack up
        if (_instantiatedFilledUI != null)
        {
            _iconElement.Remove(_instantiatedFilledUI);
            _instantiatedFilledUI = null;
        }

        if (state == MutationSlotState.Filled)
        {
            // Hide the placeholder background image
            _iconElement.style.backgroundImage = null;

            // Spawn the UXML
            if (_filledMutationUxml != null)
            {
                _instantiatedFilledUI = _filledMutationUxml.Instantiate();

                // Ensure it fills the slot space
                _instantiatedFilledUI.style.width = Length.Percent(100);
                _instantiatedFilledUI.style.height = Length.Percent(100);

                // Add it as a child to your mutation-icon container
                _iconElement.Add(_instantiatedFilledUI);
            }
        }
        else
        {
            // For Locked or Empty, just show your standard placeholder sprite
            _iconElement.style.backgroundImage = new StyleBackground(placeholderSprite);
        }
    }
}