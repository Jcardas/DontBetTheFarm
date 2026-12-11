using UnityEngine;

/// <summary>
/// Stores a multiline note on a scene object for in-Editor level or gameplay documentation.
/// Add it to objects that need an Inspector-visible note; the field has no runtime behavior.
/// </summary>
public class GameNote : MonoBehaviour
{
    [TextArea(3, 10)]
    [Tooltip("Freeform note about this scene object, visible in its Inspector component.")]
    public string note;
}