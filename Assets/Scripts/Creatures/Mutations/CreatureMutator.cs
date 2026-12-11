using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

/// <summary>
/// Replaces a creature's default socket visuals with mutation prefabs and registers any attached mutation behaviors.
/// Add it to creature prefabs and configure socket bindings/default parts; Creature recalculates stats when mutations change.
/// </summary>
public class CreatureMutator : MonoBehaviour
{
    /// <summary>
    /// Describes one attachment Transform and the optional original visual restored when its slot is empty.
    /// Configure entries on the creature prefab so mutation parts and base meshes share the same socket locations.
    /// </summary>
    [Serializable]
    public struct SocketSlot
    {
        [Tooltip("The socket Transform (e.g. Socket_Limb_FL)")]
        public Transform transform;
        [Tooltip("Optional original visual part to spawn here by default (e.g. Cow_Leg_FL). Purely visual, grants no stats.")]
        public GameObject defaultVisualPrefab;
    }

    /// <summary>
    /// Associates one mutation slot with all of its individual attachment sockets.
    /// CreatureMutator uses the mapping to validate and instantiate parts on each compatible location.
    /// </summary>
    [Serializable]
    public struct SocketBinding
    {
        [Tooltip("Mutation slot represented by these sockets.")]
        public SlotType slotType;
        [Tooltip("List of individual sockets belonging to this slot, each with its own default visual.")]
        public List<SocketSlot> sockets;
    }

    /// <summary>
    /// Defines a mutation asset and slot combination applied when the creature initializes.
    /// CreatureMutator expands flag combinations to equip the starting part in each selected slot.
    /// </summary>
    [Serializable]
    public struct StartingMutation
    {
        [Tooltip("Mutation asset equipped when this creature initializes.")]
        public MutationData mutation;
        [Tooltip("Slot or slots to receive the starting mutation; flag combinations equip it in each selected slot.")]
        public SlotType slot;
    }

    [Header("Sockets Configuration")]
    [Tooltip("Mappings from mutation slots to the creature's attachment points and their default visuals.")]
    [SerializeField] private List<SocketBinding> socketBindings = new List<SocketBinding>();
    [Tooltip("Scale multiplier applied to mutation visuals attached to this creature's sockets.")]
    [SerializeField] private float socketScaleFactor = 1f;

    [Header("Default Loadout")]
    [Tooltip("Mutations equipped automatically after default socket visuals are restored.")]
    [SerializeField] private List<StartingMutation> defaultMutations = new List<StartingMutation>();

    // Track active mutations and instances: Slot -> Data, Slot -> List of active GameObjects
    private readonly Dictionary<SlotType, MutationData> equippedMutations = new Dictionary<SlotType, MutationData>();
    private readonly Dictionary<SlotType, List<GameObject>> activePartObjects = new Dictionary<SlotType, List<GameObject>>();
    private readonly List<IMutationBehavior> activeBehaviors = new List<IMutationBehavior>();

    private Creature ownerCreature;
    private bool isInitialized;
    
    // Whenever a mutation is equipped or unequipped, this event is triggered to notify listeners (e.g., Creature) that the mutations have changed.
    public event Action OnMutationsUpdated;

    public IReadOnlyDictionary<SlotType, MutationData> EquippedMutations => equippedMutations;
    public IReadOnlyList<IMutationBehavior> ActiveBehaviors => activeBehaviors;

    private void Awake()
    {
        ownerCreature = GetComponentInParent<Creature>();
    }

    private void Start()
    {
        if (isInitialized) return;
        isInitialized = true;

        // Spawn all base visual defaults for every slot (e.g., normal cow legs, head, tail)
        RestoreAllDefaults();

        // Apply any starting mutations configured in the Inspector (overwrites defaults for that slot)
        foreach (var entry in defaultMutations)
        {
            if (entry.mutation == null) continue;

            foreach (SlotType individualSlot in Enum.GetValues(typeof(SlotType)))
            {
                if (individualSlot == SlotType.None) continue;
                if ((entry.slot & individualSlot) == individualSlot)
                {
                    EquipMutation(entry.mutation, individualSlot);
                }
            }
        }
    }

    /// <summary>
    /// Initializes visual defaults for UI preview clones and prevents Start() from overwriting them later in the frame.
    /// </summary>
    public void InitializeForPreview()
    {
        isInitialized = true;
        RestoreAllDefaults();
    }

    /// <summary>
    /// Checks if this creature has physical sockets for this slot and if the mutation fits the slot mask.
    /// </summary>
    public bool CanEquip(MutationData mutation, SlotType targetSlot)
    {
        if (mutation == null || targetSlot == SlotType.None) return false;
        if ((mutation.allowedSlots & targetSlot) == 0) return false;

        int index = socketBindings.FindIndex(b => b.slotType == targetSlot);
        return index != -1 && socketBindings[index].sockets != null && socketBindings[index].sockets.Count > 0;
    }

    /// <summary>
    /// Attaches mutation parts to the sockets, clearing any defaults or previous mutations in that slot.
    /// </summary>
    public void EquipMutation(MutationData mutation, SlotType targetSlot)
    {
        if (!CanEquip(mutation, targetSlot))
        {
            Debug.LogWarning($"[CreatureMutator] Cannot equip {mutation?.mutationName} on {targetSlot}");
            return;
        }

        // Prevent Start() from overwriting mutations applied immediately after Instantiate() (e.g., bred babies)
        if (!isInitialized)
        {
            isInitialized = true;
            RestoreAllDefaults();
        }

        // Clear existing visuals/mutations in this slot without restoring defaults yet
        ClearSlotVisuals(targetSlot);

        int bindingIndex = socketBindings.FindIndex(b => b.slotType == targetSlot);
        if (bindingIndex == -1) return;

        var binding = socketBindings[bindingIndex];
        List<GameObject> spawnedParts = new List<GameObject>();

        for (int i = 0; i < binding.sockets.Count; i++)
        {
            var socketSlot = binding.sockets[i];
            if (socketSlot.transform == null || mutation.prefab == null) continue;

            GameObject part = SpawnMutationObject(
                mutation.prefab,
                socketSlot.transform,
                defaultPart: false,
                mutationScale: mutation.localScale
            );

            // If the mutation prefab is paired (e.g., wings, legs), determine which side to keep based on the socket's local X position relative to the creature's origin.
            if (mutation.pairedPrefab)
            {
                string sockName = socketSlot.transform.name;
                bool isNamedLeft  = Regex.IsMatch(sockName, @"(?:^|[._\-\s])(L|Left|FL|RL)(?:[._\-\s\d]|$)", RegexOptions.IgnoreCase);
                bool isNamedRight = Regex.IsMatch(sockName, @"(?:^|[._\-\s])(R|Right|FR|RR)(?:[._\-\s\d]|$)", RegexOptions.IgnoreCase);

                bool useLeftSide;
                if (isNamedLeft != isNamedRight)
                {
                    useLeftSide = isNamedLeft;
                }
                else
                {
                    // Fallback to local X relative to root if the socket name has no side suffix
                    float localX = transform.InverseTransformPoint(socketSlot.transform.position).x;
                    useLeftSide = localX < -0.01f;
                }

                FilterPairedSide(part, useLeftSide);
            }

            // Hook behaviors only when attached to a live gameplay Creature (skip on UI preview clones)
            if (ownerCreature != null)
            {
                var behaviors = part.GetComponentsInChildren<IMutationBehavior>();
                foreach (var behavior in behaviors)
                {
                    behavior.Initialize(ownerCreature);
                    behavior.OnEquipped();
                    activeBehaviors.Add(behavior);
                }
            }

            spawnedParts.Add(part);
        }

        equippedMutations[targetSlot] = mutation;
        activePartObjects[targetSlot] = spawnedParts;

        // Notify all listeners (Creature stat calculations, CombatFeedback visuals, etc.)
        OnMutationsUpdated?.Invoke();
    }
    
    /// <summary>
    /// Destroys the unused side (_L or _R) of a paired mutation prefab instance using Regex
    /// to safely handle trailing suffixes like (Clone) or .001.
    /// </summary>
    private void FilterPairedSide(GameObject partInstance, bool keepLeft)
    {
        // Matches "_R" or "_L" at the end of the base name, allowing optional Blender (.001) or Unity ((Clone)) suffixes
        string sideToRemove = keepLeft ? "R" : "L";
        string sideToKeep   = keepLeft ? "L" : "R";

        Regex removeRegex = new Regex($@"_{sideToRemove}(?:[.\s_-]\d+|\s*\(Clone\))*$", RegexOptions.IgnoreCase);
        Regex keepRegex   = new Regex($@"_{sideToKeep}(?:[.\s_-]\d+|\s*\(Clone\))*$", RegexOptions.IgnoreCase);

        List<GameObject> toDestroy = new List<GameObject>();

        foreach (Transform child in partInstance.GetComponentsInChildren<Transform>(true))
        {
            if (child == partInstance.transform) continue;

            if (removeRegex.IsMatch(child.name))
            {
                toDestroy.Add(child.gameObject);
            }
            else if (keepRegex.IsMatch(child.name))
            {
                child.gameObject.SetActive(true);
            }
        }

        foreach (var obj in toDestroy)
        {
            DestroyImmediate(obj);
        }
    }

    /// <summary>
    /// Removes active mutations from a slot and reverts back to the default visuals.
    /// </summary>
    public void UnequipMutation(SlotType targetSlot)
    {
        ClearSlotVisuals(targetSlot);
        equippedMutations.Remove(targetSlot);

        // Revert to original default parts for this slot
        RestoreSlotDefaults(targetSlot);
    }

    /// <summary>
    /// Cleans up spawned mutation objects and behaviors without spawning defaults.
    /// </summary>
    private void ClearSlotVisuals(SlotType targetSlot)
    {
        if (activePartObjects.TryGetValue(targetSlot, out var parts))
        {
            foreach (var part in parts)
            {
                if (part == null) continue;

                var behaviors = part.GetComponentsInChildren<IMutationBehavior>();
                foreach (var b in behaviors)
                {
                    b.OnUnequipped();
                    activeBehaviors.Remove(b);
                }

                if (ownerCreature == null)
                    DestroyImmediate(part);
                else
                    Destroy(part);
            }
            parts.Clear();
            activePartObjects.Remove(targetSlot);
        }

        // Safety net: remove any untracked/leftover spawned children still attached to this slot's sockets
        int bindingIndex = socketBindings.FindIndex(b => b.slotType == targetSlot);
        if (bindingIndex != -1 && socketBindings[bindingIndex].sockets != null)
        {
            foreach (var socketSlot in socketBindings[bindingIndex].sockets)
            {
                if (socketSlot.transform == null) continue;
                for (int i = socketSlot.transform.childCount - 1; i >= 0; i--)
                {
                    var child = socketSlot.transform.GetChild(i).gameObject;
                    if (ownerCreature == null)
                        DestroyImmediate(child);
                    else
                        Destroy(child);
                }
            }
        }
    }

    /// <summary>
    /// Restores the default visuals configured on the sockets for a given slot.
    /// </summary>
    private void RestoreSlotDefaults(SlotType targetSlot)
    {
        if (equippedMutations.ContainsKey(targetSlot)) return;

        int bindingIndex = socketBindings.FindIndex(b => b.slotType == targetSlot);
        if (bindingIndex == -1) return;

        var binding = socketBindings[bindingIndex];
        List<GameObject> spawnedDefaults = new List<GameObject>();

        foreach (var socketSlot in binding.sockets)
        {
            if (socketSlot.transform == null || socketSlot.defaultVisualPrefab == null) continue;

            GameObject defaultPart = SpawnMutationObject(
                socketSlot.defaultVisualPrefab,
                socketSlot.transform,
                true
            );
            spawnedDefaults.Add(defaultPart);
        }

        if (spawnedDefaults.Count > 0)
        {
            activePartObjects[targetSlot] = spawnedDefaults;
        }
        
        // Notify listeners that the visuals have changed, so they can update any relevant state (e.g., Creature recalculating stats)
        OnMutationsUpdated?.Invoke();
    }

    private void RestoreAllDefaults()
    {
        foreach (var binding in socketBindings)
        {
            RestoreSlotDefaults(binding.slotType);
        }
    }

    public void UnequipAll()
    {
        var slots = new List<SlotType>(equippedMutations.Keys);
        foreach (var slot in slots)
        {
            UnequipMutation(slot);
        }
    }

    private void Reset()
    {
        AutoBindChildSockets();
    }

    /// <summary>
    /// Auto-discovers sockets while preserving any already-assigned default visual prefabs.
    /// </summary>
    private void AutoBindChildSockets()
    {
        // Cache existing default prefabs by transform so re-scanning doesn't wipe inspector setups
        Dictionary<Transform, GameObject> existingDefaults = new Dictionary<Transform, GameObject>();
        foreach (var binding in socketBindings)
        {
            if (binding.sockets == null) continue;
            foreach (var slot in binding.sockets)
            {
                if (socketSlotIsValid(slot))
                    existingDefaults[slot.transform] = slot.defaultVisualPrefab;
            }
        }

        socketBindings.Clear();

        foreach (SlotType slot in Enum.GetValues(typeof(SlotType)))
        {
            if (slot == SlotType.None) continue;

            string slotStr = slot.ToString();
            string rootName = slotStr.EndsWith("s", StringComparison.OrdinalIgnoreCase)
                ? slotStr.Substring(0, slotStr.Length - 1)
                : slotStr;

            string pattern = $@"^Socket_{rootName}s?([._\-\s\d].*|$)";
            Regex regex = new Regex(pattern, RegexOptions.IgnoreCase);

            List<Transform> foundTransforms = new List<Transform>();

            foreach (Transform child in GetComponentsInChildren<Transform>(true))
            {
                if (child == transform) continue;

                if (regex.IsMatch(child.name))
                {
                    foundTransforms.Add(child);
                }
            }

            if (foundTransforms.Count > 0)
            {
                foundTransforms.Sort((a, b) => string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase));

                List<SocketSlot> socketSlots = new List<SocketSlot>();
                foreach (var t in foundTransforms)
                {
                    existingDefaults.TryGetValue(t, out GameObject defaultPrefab);
                    socketSlots.Add(new SocketSlot
                    {
                        transform = t,
                        defaultVisualPrefab = defaultPrefab
                    });
                }

                socketBindings.Add(new SocketBinding
                {
                    slotType = slot,
                    sockets = socketSlots
                });
            }
        }

        bool socketSlotIsValid(SocketSlot s) => s.transform != null;
    }

    private GameObject SpawnMutationObject(
        GameObject visualObject,
        Transform parentPosition,
        bool defaultPart = false,
        float mutationScale = 1f)
    {
        if (visualObject == null || parentPosition == null) return null;

        GameObject part = Instantiate(visualObject, parentPosition);
    
        int parentLayer = parentPosition.gameObject.layer;
        void SetLayerRecursively(GameObject obj, int layer)
        {
            obj.layer = layer;
            foreach (Transform child in obj.transform)
            {
                SetLayerRecursively(child.gameObject, layer);
            }
        }
        SetLayerRecursively(part, parentLayer);
    
        part.transform.localPosition = Vector3.zero;
        part.transform.localRotation = Quaternion.identity;
    
        // Combine the mutation's base scale with the creature's socket scale factor
        float finalScale = defaultPart ? 1.0f : (mutationScale * socketScaleFactor);
        part.transform.localScale = Vector3.one * finalScale;
    
        return part;
    }
    
    public MutationData GetEquippedMutation(SlotType slot)
    {
        equippedMutations.TryGetValue(slot, out var mutation);
        return mutation;
    }
    
    /// <summary>
    ///  Used to copy the socket configuration from one CreatureMutator to another, for the UI preview purposes.
    /// </summary>
    /// <param name="source"></param>
    /// <param name="sourceRoot"></param>
    /// <param name="targetRoot"></param>
    public void CopySocketsFrom(CreatureMutator source, Transform sourceRoot, Transform targetRoot)
    {
        socketScaleFactor = source.socketScaleFactor;
        socketBindings.Clear();

        foreach (var binding in source.socketBindings)
        {
            var newSockets = new List<SocketSlot>();
            if (binding.sockets != null)
            {
                foreach (var s in binding.sockets)
                {
                    if (s.transform == null) continue;
                    string path = GetRelativePath(sourceRoot, s.transform);
                    Transform mapped = string.IsNullOrEmpty(path) ? targetRoot : targetRoot.Find(path);
                    if (mapped != null)
                    {
                        newSockets.Add(new SocketSlot
                        {
                            transform = mapped,
                            defaultVisualPrefab = s.defaultVisualPrefab
                        });
                    }
                }
            }

            socketBindings.Add(new SocketBinding
            {
                slotType = binding.slotType,
                sockets = newSockets
            });
        }
    }
    
    /// <summary>
    /// Destroys all children of the sockets immediately, without waiting for the end of the frame.
    /// This is useful for UI preview clones that need to reset their visuals instantly.
    /// </summary>
    public void ClearAllSocketChildrenImmediate()
    {
        foreach (var binding in socketBindings)
        {
            if (binding.sockets == null) continue;
            foreach (var s in binding.sockets)
            {
                if (s.transform == null) continue;
                for (int i = s.transform.childCount - 1; i >= 0; i--)
                    DestroyImmediate(s.transform.GetChild(i).gameObject);
            }
        }
    }

    /// <summary>
    ///  Returns the relative path from the root Transform to the target Transform, or an empty string if they are the same.
    /// </summary>
    /// <param name="root"></param>
    /// <param name="target"></param>
    /// <returns></returns>
    private static string GetRelativePath(Transform root, Transform target)
    {
        if (target == root) return string.Empty;
        var stack = new Stack<string>();
        var curr = target;
        while (curr != null && curr != root)
        {
            stack.Push(curr.name);
            curr = curr.parent;
        }
        return string.Join("/", stack);
    }
    
    public IEnumerable<MutationData> GetConfiguredStartingMutations()
    {
        return defaultMutations.ConvertAll(entry => entry.mutation); 
    }
}