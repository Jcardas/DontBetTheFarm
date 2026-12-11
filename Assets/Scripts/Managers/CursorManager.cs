using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Enumeration of different cursor types that can be used in the game. Each type corresponds to a specific cursor texture and behavior.
/// </summary>
public enum CursorType
{
    Default,
    Grab,
    EdgeScrollWest,
    EdgeScrollEast,
    EdgeScrollNorth,
    EdgeScrollSouth,
    EdgeScrollNorthWest,
    EdgeScrollNorthEast,
    EdgeScrollSouthWest,
    EdgeScrollSouthEast,
    Attack,
    Interact,
    Harvest,
    Chop,
    Reload0,
    Reload25,
    Reload50,
    Reload75,
    Reload100,
    MoveTo,
    OpenMenu,
    AssignToPen,
    EnterBarn,
    Repair
}

/// <summary>
/// Maps gameplay cursor types to textures and hotspots, exposing the active cursor through a scene singleton.
/// Add it to the gameplay scene and configure one CursorData entry for each cursor used by player controls and menus.
/// </summary>
public class CursorManager : MonoBehaviour
{
    public static CursorManager Instance { get; private set; }

    /// <summary>
    /// Maps a gameplay cursor type to its texture and pointer hotspot.
    /// CursorManager reads these entries to display the appropriate cursor for interactions and navigation.
    /// </summary>
    [System.Serializable]
    public struct CursorData
    {
        [Tooltip("Gameplay context that selects this cursor texture.")]
        public CursorType type;
        [Tooltip("Texture displayed for this cursor type; an empty texture restores the system cursor.")]
        public Texture2D texture;
        
        [Tooltip("Pixel position within the texture used as the cursor's click point.")]
        public Vector2 hotspot;
    }

    // List of cursor data that can be set in the Unity Inspector
    [Tooltip("Texture and hotspot mapping for the cursor types used by gameplay and menus.")]
    [SerializeField] private List<CursorData> cursorList;
    private Dictionary<CursorType, CursorData> _cursorDict;
    
    // The current cursor type being used. Initialized to an invalid value to ensure it gets set on first use.
    private CursorType _currentCursorType = (CursorType)(-1);

    private void Awake()
    {
        // If an instance exists, check which one has the valid cursor list
        if (Instance != null && Instance != this)
        {
            // If the existing instance has no data, replace it with this populated one
            if (Instance.cursorList == null || Instance.cursorList.Count == 0)
            {
                Destroy(Instance.gameObject);
                Instance = this;
            }
            else
            {
                // Otherwise, this duplicate is redundant
                Destroy(gameObject);
                return;
            }
        }
        else
        {
            Instance = this;
        }

        _cursorDict = new Dictionary<CursorType, CursorData>();
        for (int i = 0; i < cursorList.Count; i++)
        {
            var data = cursorList[i];
            _cursorDict[data.type] = data;
        }

        SetCursor(CursorType.Default);
    }

    /// <summary>
    /// Sets the cursor to the specified type. If the type is Default or not found in the dictionary,
    /// it resets to the default system cursor.
    ///
    /// This is a public method that can be called from other scripts to change the cursor based on game context,
    /// such as when hovering over interactive objects or during specific actions.
    /// </summary>
    /// <param name="type"> The type of cursor to set. </param>
    public void SetCursor(CursorType type)
    {
        if (_cursorDict == null)
        {
            return;
        }

        bool hasKey = _cursorDict.TryGetValue(type, out CursorData data);
        bool hasTexture = hasKey && data.texture != null;


        if (hasKey && hasTexture)
        {
            Cursor.SetCursor(data.texture, data.hotspot, CursorMode.Auto);
            _currentCursorType = type;
            return;
        }
        
        Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
        _currentCursorType = type;
    }
}