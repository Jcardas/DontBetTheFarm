using System.Collections.Generic;
using UnityEngine;

// A farm unit the player can pick and order (farmer, cows, horses). Units with no orders keep running their own AI;
// orders only override where they stand, what they work on or whom they fight. A knocked-out unit cannot stay selected.
/// <summary>
/// Tracks hover/selection state for a creature and forwards player orders to its CreatureBrain.
/// Add it to selectable unit prefabs and assign the optional ring visuals used by the world-space highlight.
/// </summary>
[RequireComponent(typeof(Creature))]
public class Selectable : MonoBehaviour
{
    static readonly List<Selectable> all = new();
    public static IReadOnlyList<Selectable> All => all;

    [Tooltip("Flat ring under the unit, shown only while it is selected.")]
    public GameObject ring;

    [Tooltip("Fainter ring shown while the mouse is over the unit, unless it is selected.")]
    public GameObject hoverRing;

    private Creature creature;
    private CreatureBrain brain;
    private bool selected;
    private bool hovered;

    public Creature Creature => creature;
    // Knocked out, or switched off while the unit is on the aliens' side: either way it can't be picked or ordered.
    public bool Down => creature == null || creature.Down || !enabled;

    public bool Selected
    {
        get => selected;
        set
        {
            bool wasSelected = selected;
            selected = value && !Down;
            if (selected && !wasSelected && creature != null)
                creature.PlayAmbientSound();
            Show();
        }
    }

    public bool Hovered
    {
        get => hovered;
        set
        {
            hovered = value && !Down;
            Show();
        }
    }

    private void Awake()
    {
        creature = GetComponent<Creature>();
        brain = GetComponent<CreatureBrain>();
    }

    private void OnEnable() => all.Add(this);
    private void OnDisable() => all.Remove(this);

    private void Update()
    {
        if (!Down) return;
        if (selected) Selected = false;
        if (hovered) Hovered = false;
    }

    private void Show()
    {
        if (ring) ring.SetActive(selected);
        if (hoverRing) hoverRing.SetActive(hovered && !selected);
        if (creature == null || creature.Highlight == null) return;
        creature.Highlight.Hovered = hovered;
        creature.Highlight.Selected = selected;
    }

    public void Command(Order order)
    {
        if (Down || brain == null) return;
        // Turn to the clicked spot at once; the NavMeshAgent alone eases round over half a second as it sets off.
        Vector3 toward = order.point - transform.position;
        toward.y = 0f;
        if (toward.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(toward);
        brain.ExecuteCommand(order);
    }

    public bool CanObey(Order order) => !Down && brain != null && brain.CanObey(order);

    public string GetCreatureName()
    {
        return creature != null ? creature.CreatureName : gameObject.name;
    }
}