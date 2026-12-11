using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Payload that describes a single context-menu action, including its label, optional visuals, and runtime callback.
/// The UI treats it as a reference so a null payload can be detected when buttons are initialized.
/// </summary>
[Serializable]
public class ContextActionData
{
    [Header("Content")]
    [Tooltip("Text shown on the context action button; supports TextMeshPro sprite tags.")]
    public string label = "Action";
    [Tooltip("Optional icon shown beside the action label.")]
    public Sprite icon;

    [Header("Styling")]
    [Tooltip("Text color override; a fully transparent color leaves the button prefab's color unchanged.")]
    public Color textColor = Color.white;
    [Tooltip("Optional background sprite override for the button.")]
    public Sprite customBackground;
    [Tooltip("Button background tint override; a fully transparent color leaves the prefab tint unchanged.")]
    public Color buttonTint = Color.white;

    /// <summary>
    /// Runtime callback invoked when the player selects this context option.
    /// </summary>
    [NonSerialized]
    public UnityAction onExecute;

    public ContextActionData() { }

    public ContextActionData(
        string label,
        UnityAction onExecute,
        Sprite icon = null,
        Color? textColor = null,
        Color? buttonTint = null,
        Sprite customBackground = null)
    {
        this.label = label;
        this.onExecute = onExecute;
        this.icon = icon;
        this.textColor = textColor ?? Color.white;
        this.buttonTint = buttonTint ?? Color.white;
        this.customBackground = customBackground;
    }
}

/// <summary>
/// Contract for world objects that can provide context-menu actions for their current state.
/// ContextInteractionManager queries it after resolving a pointer target and displays the returned action data.
/// </summary>
public interface IContextInteractable
{
    /// <summary>
    /// Returns the list of actions available for this object in its current state.
    /// Return null or an empty collection to suppress the menu.
    /// </summary>
    IReadOnlyList<ContextActionData> GetContextActions();
}

/// <summary>
/// Static event bus that separates world-space interaction queries from context-menu UI presentation.
/// ContextInteractionManager publishes open/close requests and the UI controllers subscribe to them.
/// </summary>
public static class ContextMenuEventBus
{
    // Changed Vector2 to Transform
    public static event Action<IReadOnlyList<ContextActionData>, Transform, string, string> OnRequestOpen;
    public static event Action OnRequestClose;

    public static void RequestOpen(IReadOnlyList<ContextActionData> actions, Transform targetTransform, string title, string subtitle)
    {
        OnRequestOpen?.Invoke(actions, targetTransform, title, subtitle);
    }

    public static void RequestClose() => OnRequestClose?.Invoke();
}