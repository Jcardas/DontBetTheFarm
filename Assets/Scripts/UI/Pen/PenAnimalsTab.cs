using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Implements the pen's animal-management tab for selecting animals and previewing or staging mutations.
/// PenUIController owns this helper and supplies the active pen roster, preview booth, and mutation icon template.
/// </summary>
public class PenAnimalsTab
{
    private const int HealFallbackCost = 10;
    private const int MutateHayPerSlot = 10;
    private const float DragThreshold = 8f;
    private static readonly SlotType[] Slots = { SlotType.Head, SlotType.Back, SlotType.Limbs, SlotType.Tail };

    private readonly PenUIController _ui;
    private readonly CreaturePreviewBooth _booth;
    private readonly VisualTreeAsset _iconTemplate;
    private readonly VisualElement _root;

    // A null value in _staged explicitly represents a staged removal of an equipped mutation
    private readonly Dictionary<SlotType, MutationData> _staged = new();
    private readonly Dictionary<Animal, Dictionary<SlotType, MutationData>> _stagedByAnimal = new();
    private readonly Dictionary<SlotType, VisualElement> _slotBoxes = new();
    private readonly Dictionary<SlotType, Sprite> _defaultSlotSprites = new();

    private int _index;
    private Animal _highlightedAnimal;

    // Drag-and-drop state
    private Image _dragGhost;
    private MutationData _draggingMutation;
    private SlotType? _dragSourceSlot; // Null when dragging from unlocked inventory
    private Vector2 _dragStartPos;
    private bool _isDragging;

    private readonly Label _countLbl, _nameLbl, _hpLbl, _healTextLbl, _healCostLbl, _hayCostLbl, _techCostLbl;
    private readonly Label _lvlLbl, _hpStatLbl, _spdLbl, _meleeLbl, _rangedLbl;
    private readonly VisualElement _hpFill, _slotsBox, _gridContainer, _selectedCard;
    private readonly Button _healBtn, _removeBtn, _cancelBtn, _mutateBtn;
    private readonly Label _unsavedLbl, _mutationStatusLbl;
    private readonly Image _healIcon, _mutationHayIcon, _mutationTechIcon;
    private readonly Dictionary<SlotType, (Label name, Label desc)> _slotText = new();

    private readonly VisualElement _rightPaneContent;
    private readonly VisualElement _animalsView;
    
    
    public PenAnimalsTab(PenUIController ui, VisualElement root, CreaturePreviewBooth booth, VisualTreeAsset iconTemplate)
    {
        _ui = ui;
        _root = root;
        _booth = booth;
        _iconTemplate = iconTemplate;

        var preview = root.Q("CreaturePreview") ?? root;
        _booth?.BindViewport(preview.Q("Creature3DRender") ?? root.Q("Creature3DRender"));

        var prevBtn = preview.Q<Button>("Back");
        var nextBtn = preview.Q<Button>("Forward");
        if (prevBtn != null) prevBtn.clicked += () => Cycle(-1);
        if (nextBtn != null) nextBtn.clicked += () => Cycle(1);
        
        var rightPane = root.Q("RightDetailsPane") ?? _lvlLbl?.parent?.parent?.parent;
        _rightPaneContent = rightPane;
        
        var animalsView = root.Q("AnimalsView") ?? _countLbl?.parent?.parent?.parent;
        _animalsView = animalsView;

        _countLbl = root.Q<Label>("AnimalCountLabel");
        _nameLbl = root.Q<Label>("AnimalNameLabel");
        _hpLbl = root.Q<Label>("HPValueLabel");
        _hpFill = root.Q("HPFillBar");
        _healBtn = root.Q<Button>("HealButton");
        _removeBtn = root.Q<Button>("RemoveAnimalButton");
        _healCostLbl = root.Q<Label>("HealCostLabel");
        _healIcon = root.Q<Image>("HealResourceIcon");
        _healTextLbl = root.Q<Label>("HealTextLabel");
        _slotsBox = root.Q("EquippedSlotsContainer");
        _hayCostLbl = root.Q<Label>("MutationHayCost");
        _techCostLbl = root.Q<Label>("MutationTechCost");
        _mutationHayIcon = root.Q<Image>("MutationHayIcon");
        _mutationTechIcon = root.Q<Image>("MutationTechIcon");
        _cancelBtn = root.Q<Button>("CancelMutateButton");
        _mutateBtn = root.Q<Button>("ConfirmMutateButton");
        _unsavedLbl = root.Q<Label>("MutationUnsavedLabel");
        _mutationStatusLbl = root.Q<Label>("MutationStatusLabel");
        _selectedCard = root.Q("SelectedMutationCard");
        if (_healIcon != null) _healIcon.sprite = ResourceManager.GetResourceIcon(ResourceType.Hay);
        if (_mutationHayIcon != null) _mutationHayIcon.sprite = ResourceManager.GetResourceIcon(ResourceType.Hay);
        if (_mutationTechIcon != null) _mutationTechIcon.sprite = ResourceManager.GetResourceIcon(ResourceType.Technology);

        var scroll = root.Q<ScrollView>("UnlockedMutationsScroll");
        _gridContainer = root.Q("UnlockedMutationsGrid") ?? scroll?.contentContainer;
        _gridContainer?.Clear();

        _lvlLbl = root.Q<Label>("LevelValue");
        _hpStatLbl = root.Q<Label>("MaxHealthValue");
        _spdLbl = root.Q<Label>("SpeedValue");
        _meleeLbl = root.Q<Label>("MeleeDamageValue");
        _rangedLbl = root.Q<Label>("RangedDamageValue");

        foreach (var s in Slots)
        {
            _slotText[s] = (root.Q<Label>($"{s}MutationName"), root.Q<Label>($"{s}MutationDesc"));
            var box = _slotsBox?.Q($"{s}SlotIcon");
            if (box != null)
            {
                _slotBoxes[s] = box;
                box.userData = s;

                // Cache the slot's original placeholder icon (head, back, limbs, tail) from UXML
                var img = box.Q<Image>();
                if (img != null)
                    _defaultSlotSprites[s] = img.sprite;

                SetupSlotHandlers(box, s);
            }

        }

        // Floating drag ghost
        _dragGhost = new Image
        {
            pickingMode = PickingMode.Ignore,
            style =
            {
                position = Position.Absolute,
                width = 96,
                height = 96,
                opacity = 0.85f,
                display = DisplayStyle.None
            }
        };
        _root.Add(_dragGhost);

        if (_healBtn != null) _healBtn.clicked += Heal;
        if (_removeBtn != null) _removeBtn.clicked += RemoveCurrentAnimal;
        if (_cancelBtn != null) _cancelBtn.clicked += () =>
        {
            if (_staged.Count == 0)
            {
                SoundManager.Instance?.PlayUIInvalid();
                return;
            }

            _staged.Clear();
            Refresh();
        };
        if (_mutateBtn != null) _mutateBtn.clicked += ApplyMutations;
        
        _root.schedule.Execute(UpdateLiveHealth).Every(100);
    }

    private static void SetProjectedStat(Label label, string value, bool changed)
    {
        if (label == null) return;
        label.text = value;
        label.style.color = changed
            ? new Color(0.43f, 0.86f, 0.51f)
            : Color.white;
    }

    private bool _lastKnownDown;
    
    private void UpdateLiveHealth()
    {
        if (_animalsView == null || _animalsView.resolvedStyle.display == DisplayStyle.None) return;
        if (_ui.Animals.Count == 0 || _index < 0 || _index >= _ui.Animals.Count) return;

        var animal = _ui.Animals[_index];
        if (animal.Down != _lastKnownDown)
        {
            _lastKnownDown = animal.Down;
            Refresh();
            return;
        }

        UpdateHealthUI(animal);
    }

    private void UpdateHealthUI(Animal animal)
    {
        if (animal == null) return;

        int maxHp = Mathf.Max(1, animal.CalculatedMaxHealth);
        int curHp = Mathf.Clamp(animal.CurrentHealth, 0, maxHp);
        float ratio = Mathf.Clamp01((float)curHp / maxHp);

        if (_hpFill != null) _hpFill.style.width = Length.Percent(ratio * 100f);
        if (_hpLbl != null) _hpLbl.text = $"HP: {curHp}/{maxHp}";

        int healCost = animal.HealCost > 0 ? animal.HealCost : HealFallbackCost;
        if (_healTextLbl != null) _healTextLbl.text = animal.Down ? "Revive: " : "Heal: ";
        if (_healCostLbl != null) _healCostLbl.text = healCost.ToString();
        PenUIController.SetButtonAvailability(_healBtn,
            curHp < maxHp && ResourceManager.Count(ResourceType.Hay) >= healCost);
        PenUIController.SetButtonAvailability(_removeBtn, _ui.ActivePen != null);
    }

    private void RemoveCurrentAnimal()
    {
        if (_ui.ActivePen == null || _ui.Animals.Count == 0)
        {
            SoundManager.Instance?.PlayUIInvalid();
            return;
        }

        Animal animal = _ui.Animals[_index];
        if (!_ui.ActivePen.AnimalsInPen.Contains(animal))
        {
            SoundManager.Instance?.PlayUIInvalid();
            return;
        }

        _ui.ActivePen.RemoveAnimalCompletely(animal);
        _stagedByAnimal.Remove(animal);
        _staged.Clear();
        _booth?.InvalidatePortrait(animal);
        _ui.SyncAnimals();
        _index = Mathf.Clamp(_index, 0, _ui.Animals.Count - 1);
        Refresh();
    }

    public void ResetState()
    {
        CancelDrag();
        SetSceneHighlightedAnimal(null);
        _index = 0;
        _staged.Clear();
        _stagedByAnimal.Clear();
    }

    private void Cycle(int dir)
    {
        if (_ui.Animals.Count == 0) return;
        CancelDrag();
        SaveCurrentStaging();
        _booth?.ClearLive();
        _index = (_index + dir + _ui.Animals.Count) % _ui.Animals.Count;
        LoadCurrentStaging();
        Refresh();
    }

    private void SaveCurrentStaging()
    {
        if (_index < 0 || _index >= _ui.Animals.Count) return;

        Animal animal = _ui.Animals[_index];
        if (_staged.Count == 0)
            _stagedByAnimal.Remove(animal);
        else
            _stagedByAnimal[animal] = new Dictionary<SlotType, MutationData>(_staged);
    }

    private void LoadCurrentStaging()
    {
        _staged.Clear();
        if (_index >= 0 && _index < _ui.Animals.Count &&
            _stagedByAnimal.TryGetValue(_ui.Animals[_index], out var savedStaging))
        {
            foreach (var kv in savedStaging)
                _staged[kv.Key] = kv.Value;
        }
    }

    public void Refresh()
    {
        _ui.SyncAnimals();
        bool hasAnimals = _ui.Animals.Count > 0;

        if (_animalsView != null)
        {
            foreach (var pane in _animalsView.Children())
            {
                foreach (var child in pane.Children())
                {
                    bool keepVisible = hasAnimals || child.name == "AnimalSelectionHeader";
                    child.style.display = keepVisible ? DisplayStyle.Flex : DisplayStyle.None;
                }
            }
        }

        if (!hasAnimals)
        {
            SetSceneHighlightedAnimal(null);
            if (_countLbl != null) _countLbl.text = $"0/{_ui.Capacity}";
            if (_nameLbl != null) _nameLbl.text = "No Animals in Pen";
            PenUIController.SetButtonAvailability(_healBtn, false);
            PenUIController.SetButtonAvailability(_removeBtn, false);
            PenUIController.SetButtonAvailability(_cancelBtn, false);
            PenUIController.SetButtonAvailability(_mutateBtn, false);
            if (_unsavedLbl != null) _unsavedLbl.style.display = DisplayStyle.None;
            if (_mutationStatusLbl != null) _mutationStatusLbl.text = "Add an animal to the pen to view its mutations.";
            _booth?.ClearLive();
            return;
        }

        _index = Mathf.Clamp(_index, 0, _ui.Animals.Count - 1);
        Animal animal = _ui.Animals[_index];
        animal.TryGetComponent<CreatureMutator>(out var mutator);
        SetSceneHighlightedAnimal(animal);

        if (_countLbl != null) _countLbl.text = $"{_index + 1}/{_ui.Capacity}";
        if (_nameLbl != null) _nameLbl.text = GetPenDisplayName(animal);

        // Health
        UpdateHealthUI(animal);

        // 4 Equipped Slots
        foreach (var slot in Slots)
        {
            if (!_slotBoxes.TryGetValue(slot, out var box)) continue;

            var m = Effective(mutator, slot);
            var img = box.Q<Image>();
            if (img != null)
            {
                _defaultSlotSprites.TryGetValue(slot, out var slotPlaceholder);
                img.sprite = m?.prefabSprite != null ? m.prefabSprite : slotPlaceholder;
            }

            box.RemoveFromClassList("slot-active");
            box.EnableInClassList("slot-staged", _staged.ContainsKey(slot));
            box.EnableInClassList("slot-staged-remove", _staged.TryGetValue(slot, out var stagedVal) && stagedVal == null);
        }

        // Unlocked Mutations Horizontal Scroll Grid
        if (_gridContainer != null)
        {
            _gridContainer.Clear();
            if (MutationUnlockManager.Instance != null && _iconTemplate != null)
            {
                foreach (var m in MutationUnlockManager.Instance.UnlockedMutations.Where(x => x != null))
                {
                    var item = _iconTemplate.Instantiate();
                    item.style.width = 128;
                    item.style.height = 128;
                    item.style.flexShrink = 0;

                    var img = item.Q<Image>();
                    if (img != null)
                        img.sprite = m.prefabSprite != null ? m.prefabSprite : GameConstants.Instance.DefaultSprite;

                    bool canEquipAnywhere = Slots.Any(s => CanEquipInSlot(m, s, mutator));
                    item.style.opacity = canEquipAnywhere ? 1f : 0.45f;
                    if (!canEquipAnywhere)
                        item.tooltip = $"{m.mutationName} cannot fit any available slot on this animal.";

                    item.RegisterCallback<PointerEnterEvent>(_ => { if (!_isDragging) ShowDetails(m); });
                    SetupInventoryDragHandlers(item, m, mutator);
                    _gridContainer.Add(item);
                }
            }
        }

        // Projected Stats & Equipped List
        int bonusHp = 0, bonusDmg = 0;
        float bonusSpd = 0f;
        foreach (var s in Slots)
        {
            var m = Effective(mutator, s);
            var slotRow = _slotText[s].name?.parent?.parent;
            if (slotRow != null)
                slotRow.style.display = m != null ? DisplayStyle.Flex : DisplayStyle.None;

            if (m != null)
            {
                if (_slotText[s].name != null) _slotText[s].name.text = m.mutationName;
                if (_slotText[s].desc != null) _slotText[s].desc.text = $"→ {m.GetEffectSummary()}";
                bonusHp += m.bonusMaxHealth;
                bonusDmg += m.bonusAttackDamage;
                bonusSpd += m.bonusMoveSpeed;
            }
        }

        if (_lvlLbl != null) _lvlLbl.text = "1";
        int projectedHealth = Mathf.RoundToInt(animal.MaxHealth + bonusHp);
        float projectedSpeed = animal.MoveSpeed + bonusSpd;
        int projectedDamage = Mathf.RoundToInt(animal.AttackDamage + bonusDmg);
        SetProjectedStat(_hpStatLbl, projectedHealth.ToString(),
            projectedHealth != animal.CalculatedMaxHealth);
        SetProjectedStat(_spdLbl, projectedSpeed.ToString("0.#"),
            !Mathf.Approximately(projectedSpeed, animal.CalculatedMoveSpeed));
        SetProjectedStat(_meleeLbl, projectedDamage.ToString(),
            projectedDamage != animal.CalculatedAttackDamage);
        SetProjectedStat(_rangedLbl, "0", false);

        // Cost Box & 3D Preview
        var addedMutations = _staged.Values.Where(m => m != null).ToList();
        
        // Calculate the total Hay and Technology cost to apply the staged mutations to the given animal.
        var (hay, tech) = CalculateMutationApplyCost(animal, mutator);

        if (_hayCostLbl != null) _hayCostLbl.text = hay.ToString();
        if (_techCostLbl != null) _techCostLbl.text = tech.ToString();
        PenUIController.SetButtonAvailability(_cancelBtn, _staged.Count > 0);
        int hayShort = hay - ResourceManager.Count(ResourceType.Hay);
        int techShort = tech - ResourceManager.Count(ResourceType.Technology);
        bool canMutate = _staged.Count > 0 && !animal.Down && mutator != null && hayShort <= 0 && techShort <= 0;
        PenUIController.SetButtonAvailability(_mutateBtn, canMutate);
        if (_unsavedLbl != null)
            _unsavedLbl.style.display = _staged.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        if (_mutationStatusLbl != null)
        {
            _mutationStatusLbl.text = animal.Down ? "A knocked-out animal cannot be mutated."
                : mutator == null ? "This animal cannot be mutated."
                : MutationUnlockManager.Instance == null ? "Mutation research is unavailable."
                : MutationUnlockManager.Instance.UnlockedMutations.Count == 0
                    ? "Unlock a mutation at the Barn before mutating animals."
                : _staged.Count == 0 ? "Select a mutation and slot to stage changes."
                : hayShort > 0 ? $"Need {hayShort} Hay to apply these changes."
                : techShort > 0 ? $"Need {techShort} Technology to apply these changes."
                : "Changes are unsaved. Apply them to keep the new stats.";
            _mutationStatusLbl.style.color = _staged.Count > 0 && hayShort <= 0 && techShort <= 0
                ? new Color(0.43f, 0.86f, 0.51f)
                : new Color(0.86f, 0.86f, 0.86f);
        }

        var defaultPreview = Slots.Select(s => Effective(mutator, s)).FirstOrDefault(m => m != null);
        ShowDetails(defaultPreview);
        _booth?.ShowLive(animal, s => Effective(mutator, s));
    }

    private string GetPenDisplayName(Animal animal)
    {
        string name = animal.GetCreatureName();
        if (string.IsNullOrWhiteSpace(name))
            name = animal.CreatureName;

        int sameSpeciesBefore = 0;
        foreach (Animal penAnimal in _ui.Animals)
        {
            if (penAnimal == null) continue;

            string penAnimalSpecies = penAnimal.GetCreatureName();
            if (string.IsNullOrWhiteSpace(penAnimalSpecies))
                penAnimalSpecies = penAnimal.CreatureName;
            if (penAnimalSpecies != name) continue;

            if (penAnimal == animal)
                return sameSpeciesBefore == 0 ? name : $"{name} {sameSpeciesBefore}";

            sameSpeciesBefore++;
        }

        return name;
    }

    public void ClearPreviewHighlight() => SetSceneHighlightedAnimal(null);

    private void SetSceneHighlightedAnimal(Animal animal)
    {
        if (_highlightedAnimal != null && _highlightedAnimal != animal &&
            _highlightedAnimal.TryGetComponent(out Highlight previousHighlight))
        {
            bool actuallySelected = _highlightedAnimal.TryGetComponent(out Selectable previousSelectable) &&
                                    previousSelectable.Selected;
            previousHighlight.Selected = actuallySelected;
        }

        _highlightedAnimal = animal;
        if (_highlightedAnimal != null && _highlightedAnimal.TryGetComponent(out Highlight highlight))
            highlight.Selected = true;
    }

    // Dragging FROM the unlocked mutations bar
    private void SetupInventoryDragHandlers(VisualElement item, MutationData mutation, CreatureMutator mutator)
    {
        item.RegisterCallback<PointerDownEvent>(evt =>
        {
            if (evt.button != 0) return;
            BeginPointerTracking(item, evt.pointerId, evt.position, mutation, sourceSlot: null);
            ShowDetails(mutation);
        });

        item.RegisterCallback<PointerMoveEvent>(evt =>
        {
            if (_draggingMutation != mutation || _dragSourceSlot != null || !item.HasPointerCapture(evt.pointerId)) return;
            HandlePointerMove(evt.position, mutator);
        });

        item.RegisterCallback<PointerUpEvent>(evt =>
        {
            if (_draggingMutation != mutation || _dragSourceSlot != null) return;
            if (item.HasPointerCapture(evt.pointerId))
                item.ReleasePointer(evt.pointerId);

            bool wasDragging = _isDragging;
            CancelDrag();

            if (wasDragging)
            {
                SlotType? hoveredSlot = GetSlotUnderPointer(evt.position);
                if (hoveredSlot.HasValue && CanEquipInSlot(mutation, hoveredSlot.Value, mutator))
                {
                    StageMutation(hoveredSlot.Value, mutation, mutator);
                    Refresh();
                }
            }
            else
            {
                // Click fallback: equip into the first valid allowed slot
                var targetSlot = Slots.Cast<SlotType?>().FirstOrDefault(s => CanEquipInSlot(mutation, s.Value, mutator));
                if (targetSlot.HasValue)
                {
                    StageMutation(targetSlot.Value, mutation, mutator);
                    Refresh();
                }
            }
        });

        item.RegisterCallback<PointerCaptureOutEvent>(_ =>
        {
            if (_draggingMutation == mutation && _dragSourceSlot == null)
                CancelDrag();
        });
    }

    // Hover & Dragging FROM an equipped/staged slot
    private void SetupSlotHandlers(VisualElement box, SlotType slot)
    {
        box.RegisterCallback<PointerEnterEvent>(_ =>
        {
            if (_isDragging || _ui.Animals.Count == 0) return;
            _ui.Animals[_index].TryGetComponent<CreatureMutator>(out var mutator);
            ShowDetails(Effective(mutator, slot));
        });

        box.RegisterCallback<PointerDownEvent>(evt =>
        {
            if (evt.button != 0 || _ui.Animals.Count == 0) return;
            _ui.Animals[_index].TryGetComponent<CreatureMutator>(out var mutator);
            var current = Effective(mutator, slot);

            if (current == null) return;

            BeginPointerTracking(box, evt.pointerId, evt.position, current, sourceSlot: slot);
            ShowDetails(current);
        });

        box.RegisterCallback<PointerMoveEvent>(evt =>
        {
            if (_dragSourceSlot != slot || !box.HasPointerCapture(evt.pointerId)) return;
            _ui.Animals[_index].TryGetComponent<CreatureMutator>(out var mutator);
            HandlePointerMove(evt.position, mutator);
        });

        box.RegisterCallback<PointerUpEvent>(evt =>
        {
            if (_dragSourceSlot != slot) return;
            if (box.HasPointerCapture(evt.pointerId))
                box.ReleasePointer(evt.pointerId);

            var mutation = _draggingMutation;
            bool wasDragging = _isDragging;
            CancelDrag();

            if (!wasDragging || _ui.Animals.Count == 0 || mutation == null) return;

            _ui.Animals[_index].TryGetComponent<CreatureMutator>(out var mutator);
            SlotType? hoveredSlot = GetSlotUnderPointer(evt.position);

            // Dropped back onto the same slot -> do nothing
            if (hoveredSlot == slot) return;

            // Dropped onto a DIFFERENT slot -> move it only if allowed and creature supports that slot
            if (hoveredSlot.HasValue)
            {
                if (CanEquipInSlot(mutation, hoveredSlot.Value, mutator))
                {
                    UnstageOrRemoveSlot(slot, mutator);
                    StageMutation(hoveredSlot.Value, mutation, mutator);
                    Refresh();
                }
                return;
            }

            // Dropped outside any slot (off the creature) -> unequip/remove
            UnstageOrRemoveSlot(slot, mutator);
            Refresh();
        });

        box.RegisterCallback<PointerCaptureOutEvent>(_ =>
        {
            if (_dragSourceSlot == slot)
                CancelDrag();
        });
    }

    private void BeginPointerTracking(VisualElement target, int pointerId, Vector2 startPos, MutationData mutation, SlotType? sourceSlot)
    {
        _draggingMutation = mutation;
        _dragSourceSlot = sourceSlot;
        _dragStartPos = startPos;
        _isDragging = false;
        target.CapturePointer(pointerId);
    }

    private void HandlePointerMove(Vector2 worldPointerPos, CreatureMutator mutator)
    {
        if (!_isDragging && Vector2.Distance(worldPointerPos, _dragStartPos) >= DragThreshold)
        {
            _isDragging = true;
            _dragGhost.sprite = _draggingMutation.prefabSprite != null
                ? _draggingMutation.prefabSprite
                : GameConstants.Instance.DefaultSprite;
            _dragGhost.style.display = DisplayStyle.Flex;
            _dragGhost.BringToFront();
        }

        if (_isDragging)
        {
            UpdateGhostPosition(worldPointerPos);
            HighlightDropTargets(_draggingMutation, mutator, worldPointerPos);
        }
    }

    private void UpdateGhostPosition(Vector2 worldPointerPos)
    {
        Vector2 localPos = _root.WorldToLocal(worldPointerPos);
        _dragGhost.style.left = localPos.x - 48f;
        _dragGhost.style.top = localPos.y - 48f;
    }

    private void HighlightDropTargets(MutationData mutation, CreatureMutator mutator, Vector2 worldPointerPos)
    {
        SlotType? hovered = GetSlotUnderPointer(worldPointerPos);
        foreach (var kv in _slotBoxes)
        {
            if (_dragSourceSlot == kv.Key)
            {
                kv.Value.RemoveFromClassList("slot-drop-valid");
                kv.Value.RemoveFromClassList("slot-drop-invalid");
                kv.Value.RemoveFromClassList("slot-drop-hover");
                continue;
            }

            bool allowed = IsSlotAllowed(mutation, kv.Key, mutator);
            bool valid = CanEquipInSlot(mutation, kv.Key, mutator);

            kv.Value.EnableInClassList("slot-drop-valid", valid);
            kv.Value.EnableInClassList("slot-drop-invalid", !allowed);
            kv.Value.EnableInClassList("slot-drop-hover", valid && hovered == kv.Key);
        }
    }

    private SlotType? GetSlotUnderPointer(Vector2 worldPointerPos)
    {
        foreach (var kv in _slotBoxes)
        {
            if (kv.Value.worldBound.Contains(worldPointerPos))
                return kv.Key;
        }
        return null;
    }

    private static bool IsSlotAllowed(MutationData m, SlotType slot, CreatureMutator mutator) =>
        m != null && (mutator != null ? mutator.CanEquip(m, slot) : (m.allowedSlots & slot) != 0);

    private bool CanEquipInSlot(MutationData m, SlotType slot, CreatureMutator mutator) =>
        IsSlotAllowed(m, slot, mutator) && Effective(mutator, slot) != m;

    private void StageMutation(SlotType slot, MutationData mutation, CreatureMutator mutator)
    {
        if (!IsSlotAllowed(mutation, slot, mutator)) return;

        if (mutator != null && mutator.GetEquippedMutation(slot) == mutation)
            _staged.Remove(slot);
        else
        {
            _staged[slot] = mutation;
            SoundManager.Instance?.PlayUISFX(_ui.MutationEquipSound);
        }
    }

    private void UnstageOrRemoveSlot(SlotType slot, CreatureMutator mutator)
    {
        var currentlyEquipped = mutator?.GetEquippedMutation(slot);

        if (_staged.ContainsKey(slot) && _staged[slot] != null)
        {
            _staged.Remove(slot);
            SoundManager.Instance?.PlayUISFX(_ui.MutationRemoveSound);
        }
        else if (currentlyEquipped != null)
        {
            _staged[slot] = null;
            SoundManager.Instance?.PlayUISFX(_ui.MutationRemoveSound);
        }
    }

    private void CancelDrag()
    {
        _draggingMutation = null;
        _dragSourceSlot = null;
        _isDragging = false;
        if (_dragGhost != null)
            _dragGhost.style.display = DisplayStyle.None;

        foreach (var box in _slotBoxes.Values)
        {
            box.RemoveFromClassList("slot-drop-valid");
            box.RemoveFromClassList("slot-drop-invalid");
            box.RemoveFromClassList("slot-drop-hover");
        }
    }

    private MutationData Effective(CreatureMutator mut, SlotType slot) =>
        _staged.TryGetValue(slot, out var m) ? m : mut?.GetEquippedMutation(slot);

    private void Heal()
    {
        if (_ui.Animals.Count == 0) return;
        var a = _ui.Animals[_index];
        int cost = a.HealCost > 0 ? a.HealCost : HealFallbackCost;

        bool healed = false;
        if (_ui.ActivePen != null)
        {
            healed = _ui.ActivePen.TryHealSingleAnimal(a);
        }
        else if (a.CurrentHealth < a.CalculatedMaxHealth && ResourceManager.Spend(ResourceType.Hay, cost))
        {
            a.HealToFull();
            healed = true;
        }

        if (healed)
        {
            _lastKnownDown = a.Down;
            _booth?.InvalidatePortrait(a);
            Refresh();
        }
    }
    
    /// <summary>
    /// Calculates the total Hay and Technology cost to apply the staged mutations to the given animal.
    /// Returns a tuple of (hayCost, techCost). If the animal is null or there are no staged mutations, returns (0, 0).
    /// The cost is calculated based on the number of existing mutations on the animal, the base feed cost, and the instability multiplier for each new mutation being applied.
    /// </summary>
    /// <param name="animal"></param>
    /// <param name="mutator"></param>
    /// <returns></returns>
    private (int hayCost, int techCost) CalculateMutationApplyCost(Animal animal, CreatureMutator mutator)
    {
        if (animal == null || _staged.Count == 0) return (0, 0);

        // Count how many mutations are already permanently equipped on slots we are NOT removing
        int existingCount = 0;
        if (mutator != null)
        {
            foreach (var s in Slots)
            {
                if (mutator.GetEquippedMutation(s) != null && !_staged.ContainsKey(s))
                    existingCount++;
            }
        }

        int hayTotal = 0;
        int techTotal = 0;
        int baseFeed = Mathf.Max(5, Mathf.RoundToInt(animal.BreedingCost * 0.5f));

        foreach (var kv in _staged)
        {
            if (kv.Value == null)
            {
                // Stripping an existing mutation costs a small metabolic recovery fee
                hayTotal += 5;
                continue;
            }

            // Each new graft increases surgical instability (+50% Tech per existing mutation on the creature)
            float instabilityMultiplier = 1f + (0.5f * existingCount);
            int partBaseTech = Mathf.Max(5, Mathf.RoundToInt(kv.Value.mutationCost * 0.5f));

            techTotal += Mathf.RoundToInt(partBaseTech * instabilityMultiplier);
            hayTotal += baseFeed + 10;
            existingCount++;
        }

        return (hayTotal, techTotal);
    }

    private void ApplyMutations()
    {
        if (_ui.Animals.Count == 0 || _staged.Count == 0)
        {
            SoundManager.Instance?.PlayUIInvalid();
            return;
        }

        var animal = _ui.Animals[_index];
        if (animal.Down)
        {
            SoundManager.Instance?.PlayUIInvalid();
            return;
        }
        animal.TryGetComponent<CreatureMutator>(out var mut);
        if (mut == null)
        {
            SoundManager.Instance?.PlayUIInvalid();
            return;
        }

        var (hay, tech) = CalculateMutationApplyCost(animal, mut);
        if (ResourceManager.Count(ResourceType.Hay) < hay || ResourceManager.Count(ResourceType.Technology) < tech)
        {
            SoundManager.Instance?.PlayUIInvalid();
            return;
        }

        ResourceManager.Spend(ResourceType.Hay, hay);
        ResourceManager.Spend(ResourceType.Technology, tech);

        if (mut != null)
        {
            foreach (var kv in _staged)
            {
                if (kv.Value == null)
                {
                    mut.UnequipMutation(kv.Key);
                }
                else if (mut.CanEquip(kv.Value, kv.Key))
                {
                    mut.EquipMutation(kv.Value, kv.Key);
                }
            }
        }

        _booth?.InvalidatePortrait(animal);
        _staged.Clear();
        _stagedByAnimal.Remove(animal);
        SoundManager.Instance?.PlayUISFX(_ui.MutationApplySound);
        Refresh();
        TutorialManager.NotifyAnimalMutated();
        // Confirm it worked, then put the label back
        if (_mutateBtn != null)
        {
            _mutateBtn.text = "Mutated!";
            _mutateBtn.schedule.Execute(() => { if (_staged.Count == 0) _mutateBtn.text = "Mutate"; }).StartingIn(1500);
        }
    }

    private void ShowDetails(MutationData m)
    {
        if (_selectedCard == null) return;
        var img = _selectedCard.Q<Image>();
        if (img != null)
            img.sprite = m?.prefabSprite != null ? m.prefabSprite : GameConstants.Instance.DefaultSprite;

        var costSection = _selectedCard.Q("Cost");
        if (costSection != null) costSection.style.display = DisplayStyle.None;

        var labels = _selectedCard.Query<Label>().ToList();
        if (labels.Count < 5) return;
        labels[0].style.fontSize = 20;
        labels[0].style.whiteSpace = WhiteSpace.Normal;
        labels[0].text = m != null ? m.mutationName : "Select a Mutation";
        labels[2].text = m != null ? string.Join(", ", Slots.Where(s => (m.allowedSlots & s) != 0)) : "None";
        labels[4].text = m != null ? m.GetEffectSummary() : "Hover or drag a mutation";
    }
}