using UnityEngine;
using UnityEngine.InputSystem;

// Sandbox testing aid: spawn any alien or animal on the ground under the cursor, any time in Play.
// K spawns the picked type, [ and ] change the pick, clicking a name in the menu picks it, ` hides the menu.
/// <summary>
/// Provides an in-game sandbox panel for spawning configured creature prefabs under the pointer.
/// Add it to a test scene and assign the creature prefabs; it is intended for play-mode testing, not normal player controls.
/// </summary>
public class AlienSpawnKey : MonoBehaviour
{
    [Tooltip("Every type the spawner can drop. The menu lists them in this order.")]
    public GameObject[] creatures;

    [Tooltip("Show the on-screen prefab picker; the backquote key toggles it during play.")]
    [SerializeField] bool showMenu = true;

    int picked;
    Vector2 scroll;
    Rect menuRect = new(10, 10, 210, 0);

    readonly Plane ground = new(Vector3.up, Vector3.zero);

    GameObject Picked => creatures != null && creatures.Length > 0 ? creatures[Mathf.Clamp(picked, 0, creatures.Length - 1)] : null;

    void Update()
    {
        Keyboard keys = Keyboard.current;
        if (keys == null || creatures == null || creatures.Length == 0) return;

        if (keys.backquoteKey.wasPressedThisFrame) showMenu = !showMenu;
        if (keys.rightBracketKey.wasPressedThisFrame) picked = (picked + 1) % creatures.Length;
        if (keys.leftBracketKey.wasPressedThisFrame) picked = (picked + creatures.Length - 1) % creatures.Length;

        if (keys.kKey.wasPressedThisFrame) SpawnUnderCursor();
    }

    void SpawnUnderCursor()
    {
        GameObject prefab = Picked;
        if (!prefab || Mouse.current == null || !Camera.main) return;

        Vector2 mouse = Mouse.current.position.ReadValue();
        if (showMenu && menuRect.Contains(new Vector2(mouse.x, Screen.height - mouse.y))) return;

        Ray ray = Camera.main.ScreenPointToRay(mouse);
        if (!ground.Raycast(ray, out float along)) return;

        GameObject spawned = Instantiate(prefab, ray.GetPoint(along), Quaternion.identity);
        // Bred and bought animals remember the prefab they came from; the preview booth and breeding read it.
        if (spawned.TryGetComponent(out Animal animal) && prefab.TryGetComponent(out Animal source))
            animal.SourcePrefab = source;
    }

    void OnGUI()
    {
        if (!showMenu || creatures == null || creatures.Length == 0) return;

        const float row = 22f;
        float listHeight = Mathf.Min(creatures.Length * row, Screen.height * 0.6f);
        menuRect.height = listHeight + 58f;

        GUILayout.BeginArea(menuRect, GUI.skin.box);
        GUILayout.Label("Spawn: K   Pick: [ ]   Hide: `");
        scroll = GUILayout.BeginScrollView(scroll, GUILayout.Height(listHeight));
        for (int i = 0; i < creatures.Length; i++)
        {
            if (!creatures[i]) continue;
            string label = i == picked ? "> " + creatures[i].name : creatures[i].name;
            if (GUILayout.Toggle(i == picked, label, GUI.skin.button, GUILayout.Height(row - 2f))) picked = i;
        }
        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }
}
