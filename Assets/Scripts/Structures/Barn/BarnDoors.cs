using UnityEngine;

// Slides the barn's double doors open and closed in local space. Attached to the active barn visual so swapping
// between intact and broken barn prefabs cleanly enables or disables door control.
/// <summary>
/// Animates the active barn model's left and right doors between closed and open local positions.
/// BarnHangar sends door state changes to this component on whichever intact or broken barn visual is active.
/// </summary>
public class BarnDoors : MonoBehaviour
{
    [Tooltip("Transform of the left door panel to animate.")]
    [SerializeField] Transform leftDoor;
    [Tooltip("Transform of the right door panel to animate.")]
    [SerializeField] Transform rightDoor;
    [Tooltip("Local offset the left door slides when fully open.")]
    [SerializeField] Vector3 leftOpenOffset = new(-1.5f, 0f, 0f);
    [Tooltip("Local offset applied to the right door when fully open.")]
    [SerializeField] Vector3 rightOpenOffset = new(1.5f, 0f, 0f);
    [Tooltip("Door travel speed as normalized open amount per second.")]
    [SerializeField] float slideSpeed = 2f;

    Vector3 leftClosedPos, rightClosedPos;
    float openAmount;
    bool targetOpen;

    public bool IsFullyOpen => Mathf.Approximately(openAmount, 1f);

    void Awake()
    {
        if (leftDoor) leftClosedPos = leftDoor.localPosition;
        if (rightDoor) rightClosedPos = rightDoor.localPosition;
    }

    public void SetOpen(bool open) => targetOpen = open;

    void Update()
    {
        openAmount = Mathf.MoveTowards(openAmount, targetOpen ? 1f : 0f, slideSpeed * Time.deltaTime);
        if (leftDoor) leftDoor.localPosition = Vector3.Lerp(leftClosedPos, leftClosedPos + leftOpenOffset, openAmount);
        if (rightDoor) rightDoor.localPosition = Vector3.Lerp(rightClosedPos, rightClosedPos + rightOpenOffset, openAmount);
    }
}