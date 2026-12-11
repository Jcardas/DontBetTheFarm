using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Rotates the clock face and updates the displayed day number from TimeManager.
/// Add it to the clock HUD and assign its face Image and day-number TextMeshPro label.
/// </summary>
public class ClockScript : MonoBehaviour
{
    [Tooltip("Clock-face Image rotated to match the current in-game hour.")]
    public Image clockFace;
    [Tooltip("TextMeshPro label updated with the current day number.")]
    public TMP_Text dayText;

    void Update()
    {
        clockFace.rectTransform.rotation = Quaternion.Euler(0, 0, TimeManager.Instance.getClockDegrees());
        dayText.text = "Day " + TimeManager.Instance.getDay().ToString();
    }
}
