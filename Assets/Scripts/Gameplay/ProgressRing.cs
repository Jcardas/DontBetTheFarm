using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

// A small ring over a unit's head that fills while it works (chopping, harvesting).
// The work calls Set every frame it runs, and a frame with no call hides the ring, so work that is cut short
// (new order, a fight, knocked out) can't leave it showing. The farmer's reload shows on a copy beside him (Shotgun).
/// <summary>
/// Shows a world-space fill ring while a work or reload task reports progress.
/// Assign its fill Image under a world-space canvas; Gatherer and Shotgun update the ring through Set.
/// </summary>
public class ProgressRing : MonoBehaviour
{
    [Tooltip("The filled ring. Its parent is the world-space canvas that is shown or hidden.")]
    public Image fill;

    static Material onTop;

    float fraction;
    Color tint;
    bool busy;

    // Drawn over the scenery, so a tree crown or the barn between the camera and the unit can't hide the ring.
    void Awake()
    {
        if (!onTop)
        {
            onTop = new Material(Canvas.GetDefaultCanvasMaterial());
            onTop.SetInt("unity_GUIZTestMode", (int)CompareFunction.Always);
        }
        foreach (var layer in fill.transform.parent.GetComponentsInChildren<Graphic>(true)) layer.material = onTop;
    }

    public void Set(float fraction, Color tint)
    {
        this.fraction = fraction;
        this.tint = tint;
        busy = true;
    }

    void LateUpdate()
    {
        var view = fill.transform.parent;
        view.gameObject.SetActive(busy);
        if (!busy) return;
        busy = false;
        fill.fillAmount = Mathf.Clamp01(fraction);
        fill.color = tint;
        if (Camera.main) view.rotation = Camera.main.transform.rotation; // faces the screen at any camera angle
    }
}
