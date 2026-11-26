# Custom UI for Unity

[![Unity Version](https://img.shields.io/badge/Unity-6000.0+-blue.svg)](https://unity.com/)

A high-performance, data-driven UI framework that extends and enhances Unity's built-in UI system with robust components designed for large-scale projects.

## Quick Links
- [About](#about)
- [Installation](#installation)
- [Getting Started](#getting-started)
- [Component Quick Reference](#component-quick-reference)
- [Components](#components)
- [IItem Interface](#iitem-interface)
- [Editor Extensions](#editor-extensions)
- [Troubleshooting](#troubleshooting)

---

## About

This framework enhances Unity's UI package with:

- **Better Performance** - Data-driven components with built-in pooling
- **Greater Control** - More granular state management and event handling
- **Production Ready** - Built for large-scale projects with complex UI needs
- **Unity Native** - Extends existing UI components rather than replacing them

### Philosophy

Rather than replacing Unity's UI entirely, this framework provides drop-in replacements and extensions that prioritize:
- Performance and scalability over memory usage
- Developer experience and code-first workflows
- Efficiency over designer convenience in some areas
- Robust behavior in complex scenarios

---

## Installation

### Requirements
- Unity 6000.0 or higher
- Unity UI 2.0.0
- Unity Animation module (`com.unity.modules.animation`) — required by CustomInteractable's Animation transition. It is included in the default manifest; do not strip it (see [Custom Interactable](#custom-interactable))

### Setup (recommended: package registry)

Installing from the registry lets you see every released version in Package Manager, update with one click, and pick the version that matches your Unity version.

1. Add the scoped registry (once per project — it also covers any other `com.tomasgut` package):
   - Open **Edit → Project Settings → Package Manager**
   - Under **Scoped Registries**, click **+** and fill in:
     - **Name:** `Tomas Gut`
     - **URL:** `https://registry.npmjs.org`
     - **Scope(s):** `com.tomasgut`
   - Click **Save**
2. Install the package:
   - Open **Window → Package Manager**
   - Go to **My Registries → Tomas Gut → Custom UI** and click **Install**
   - If the package is not listed, click **+ → Install package by name…**, enter `com.tomasgut.customui` and click **Install**
   - On Unity 6.3 and newer, Package Manager may show that the package has **no signature**. This is expected: the package is not signed with a Unity Cloud organization. It is only a warning and does not affect installation or use
3. Choose a version:
   - Select the package and open the **Version History** tab to install a specific version

| Package version | Unity version |
|---|---|
| 1.0.x | 6000.0 or higher |
| 1.6.x | 6000.6 or higher |

Alternatively, add the registry and package directly to `Packages/manifest.json`:

```json
{
  "scopedRegistries": [
    {
      "name": "Tomas Gut",
      "url": "https://registry.npmjs.org",
      "scopes": [ "com.tomasgut" ]
    }
  ],
  "dependencies": {
    "com.tomasgut.customui": "1.0.0"
  }
}
```

### Updating

Package Manager shows an **Update** button when a newer version is published. Upgrading Unity does **not** switch the package version automatically — pick the matching version from **Version History** yourself.

### Moving from the GitLab registry or GitLab git URL

The package moved from GitLab to GitHub, and GitLab no longer receives new versions. If your project still uses the old setup:
1. In **Project Settings → Package Manager → Scoped Registries**, remove the registry with the URL `https://gitlab.com/api/v4/projects/79764325/packages/npm/`
2. If you installed by git URL, remove `com.tomasgut.customui` in Package Manager
3. Follow the [setup](#setup-recommended-package-registry) steps above

### Alternative: git URL

If you cannot add a scoped registry, install via **+ → Install package from git URL…**, with the release tag at the end:
- `https://github.com/TomasGut/customui.git#1.0.0`

This installs a single fixed release: Package Manager cannot show other versions or offer updates. To change version, replace the tag (e.g. `#1.6.0` for Unity 6000.6).

---

## Getting Started

### Next Steps
1. Replace the default EventSystem:
    - Add the `CustomEventSystem` script to your EventSystem GameObject
2. (Optional) Enable localization support:
    - Add `UNITY_LOCALIZATION` to Scripting Define Symbols
    - Go to: Project Settings → Player → Other Settings → Scripting Define Symbols
3. Read about [CustomInteractable](#custom-interactable) and [CustomEventSystem](#custom-event-system) for core knowledge
4. Explore the [Components](#components) section for detailed documentation
5. Check out example scenes in the `Examples/` folder (if available)

---

## Component Quick Reference

| Unity Component | Custom Replacement | Key Difference |
|----------------|---------------------|-----------------|
| Selectable | [CustomInteractable](#custom-interactable) | 6 states instead of 4, true selection support |
| Button | [CustomButton](#custom-button) | Action events instead of UnityEvents, optional toggle mode, lockable state |
| Toggle | *(none)* | Merged to CustomButton |
| ScrollRect | [CustomScrollView](#custom-scroll-view) | Data-driven with pooling, single-axis only |
| ScrollRect | [CustomGridView](#custom-grid-view) | Data-driven with pooling, both axis |
| ScrollRect | [CustomTreeView](#custom-tree-view) | Hierarchical, data-driven with pooling, selection survives expand/collapse |
| Dropdown/TMP_Dropdown | [CustomDropdown](#custom-dropdown) | Fixed or dynamic modes, data-driven |
| *(none)* | [CustomSelector](#custom-selector) | New component for left/right option selection |
| *(none)* | [CustomInputFieldExtension](#custom-input-field-extension) | Links TMP_InputField to custom event system |
| TextMeshProUGUI | [CustomLocalizableText](#custom-localizable-text) | Built-in LocalizedString binding (no separate LocalizeStringEvent needed) |
| *(interface)* | [IItem](#iitem-interface) | Contract every prefab consumed by ScrollView / GridView / TreeView / Dropdown must implement |

---

## Components

### Custom Event System

#### Original
None - extends Unity's EventSystem

#### Premise
Unity's default EventSystem works with any Selectable component. This custom implementation is specifically designed to work exclusively with CustomInteractable classes, ensuring proper focus management and navigation behavior across all custom components in the framework.

#### Key Features
- Adjusted navigation that only accepts CustomInteractable classes as valid focusable objects
- Consistent behavior across all custom UI components
- Prevents conflicts between Unity's default Selectables and custom components

#### Variables
No additional variables - uses Unity's EventSystem variables

#### Implementation
Simply add the CustomEventSystem script to the same GameObject as your EventSystem component. The script will automatically handle navigation for all CustomInteractable-derived components.

---

### Custom Interactable

#### Replaces
Unity's Selectable

#### Premise
Unity's original Selectable has a fundamental design issue: its "selected" state actually represents a focused/highlighted state, meaning only one object could be "selected" at a time. This creates confusion and limits functionality. CustomInteractable separates these concepts, providing true multi-selection support alongside proper focus/highlight management.

#### Key Features
- **6 distinct states** instead of Unity's 4 ambiguous ones
- **True selection support** - multiple items can be selected simultaneously
- **Separate highlight/focus** - only one item highlighted at a time
- **Locked state** - interactive but triggers alternative actions for player feedback
- **Enhanced transitions** - more scalable color tinting and material property control

**State Breakdown:**
- **Normal** - Default state when not interacted with
- **Highlighted** - Mouse hover or gamepad/keyboard focus (only one at a time)
- **Pressed** - Currently being clicked or activated
- **Selected** - Marked as selected (multiple items can be selected)
- **Locked** - Interactive but triggers alternative action. Reserved by the base class (it owns a color/trigger slot), but never entered automatically — derived components drive it (e.g. `CustomButton.isLocked`)
- **Disabled** - Non-interactive state

**Transition Types:**
- **None** - No visual feedback
- **Color Tint** - Change colors of multiple target graphics (more scalable)
- **Material** - Swap material properties by variable name
- **Animation** - Trigger animation states

#### Variables
- **Common**
  - **Interactable** - Whether the element responds to input. When false the element enters the Disabled state. Also honors parent `CanvasGroup.interactable`, so disabling a parent group disables the element. Read via `interactable`, change via `SetInteractable(bool)`
  - **Transition** - Visual transition type (None, ColorTint, Material, Animation)
- **Navigation**
  - **IsNavigable** - If the element can be accessed by navigating to it
  - **Navigation** - Four navigations for four directions, bool whenever it is possible to navigate to the direction from this element, optional explicit interactable to which the naviagtion will go when navigated to the direction, when the interactable is null automatic navigation will be used.
- **Transition based**
  - **ColorTint**
    - **TargetGraphicsStyles** - Array of targeted style in which multiple targeted graphics can be assigned to multiple color styles (CustomColorBlocks)
  - **Material**
    - **MaterialTargetsValue** - Array of targeted graphics to which material variables will be assigned
    - **TransitionTriggersBlockValue** - Block of Material parameter names, with curve for more specific transition
  - **Animation**
    - **TransitionTriggersBlockValue** - Block of Animator parameter names, same as base unity
    - **Requires** an `Animator` component on the same GameObject and the Unity Animation module (`com.unity.modules.animation`). The old `PACKAGE_ANIMATION` compile guard was removed, so if the module is stripped from `Packages/manifest.json` the component fails to compile rather than silently no-opping
    - ⚠️ **Single-trigger reset:** for performance, each state change resets only the previously fired trigger before setting the new one (instead of resetting all six every time). Don't drive triggers on this Animator from other scripts, or stale triggers can leak into the next transition

**Events:**
- **onFocusedChanged** - `Action<bool, CustomInteractable>` fired when the element gains or loses highlight/focus (mouse enter/exit or navigation). The bool is the new focus state
- **onSelectedChanged** - `Action<bool, CustomInteractable>` fired when the element's selection flips via `SetSelected(bool)`. The bool is the new selection state
- **onSubmitted** - `Action` fired by the CustomEventSystem when a submit input is received while this element is focused
- **onCancelled** - `Action` fired by the CustomEventSystem when a cancel input is received while this element is focused

#### Implementation
Use exactly like Unity's Selectable component. Add to any GameObject and configure transitions and navigation in the inspector. All derived components (CustomButton, CustomToggle, etc.) automatically inherit this functionality.

```csharp
[SerializeField] private CustomInteractable element;

void Start()
{
    element.onSelectedChanged += HandleSelectionChanged;
    element.onFocusedChanged += HandleFocusChanged;
    element.onSubmitted += HandleSubmit;
}

void HandleSelectionChanged(bool isSelected, CustomInteractable source) { }
void HandleFocusChanged(bool isFocused, CustomInteractable source) { }
void HandleSubmit() { }
```

---

### IItem Interface

#### Premise
The data-driven components in this framework — CustomScrollView, CustomGridView, CustomTreeView, and CustomDropdown — don't own their row visuals. They own a pool of prefab instances and a list of data, and they need a uniform way to bind data into a row, recycle it, and reflect selection without knowing anything about how the row is laid out. `IItem` is that contract: any prefab script consumed by these components must implement it.

#### Methods
- **OnItemSet(IdentifiableData newData, int dataIndex)** — Bind data into the row's visuals. Called every time the row is recycled to a new data entry, so it must be idempotent and not assume a clean slate
- **OnItemRelease()** — Called when the row is returned to the pool (scrolled off-screen, data removed, etc.). Use it to unsubscribe from events, release references, and clear any state that shouldn't leak into the next bind
- **SetItemSelection(bool isSelected)** — Update the selection visual. Called by the parent component whenever the row's selection state flips, including when a pooled row is re-bound to an id that was selected while it was off-screen
- **GetItemTransform()** — Return the row's `RectTransform`. Used by the parent component for layout, measurement, and positioning
- **GetItemId()** — Return the id of the currently bound entry (typically cached from `OnItemSet`)
- **GetItemIndex()** — Return the current data index of the bound entry (typically cached from `OnItemSet`)

#### Implementation
Implement the interface on any `MonoBehaviour` and assign the prefab to the parent component's `ItemPrefab` field (or `LabelBehaviour` field for CustomDropdown).

```csharp
public class InventoryRow : MonoBehaviour, IItem
{
    [SerializeField] private TextMeshProUGUI nameLabel;
    [SerializeField] private Image selectionHighlight;
    [SerializeField] private RectTransform rowTransform;

    private uint boundId;
    private int boundIndex;

    public void OnItemSet(IdentifiableData newData, int dataIndex)
    {
        ItemData data = newData as ItemData;
        if (object.ReferenceEquals(data, null) == false)
        {
            this.nameLabel.SetText(data.displayName);
            this.boundId = data.id;
            this.boundIndex = dataIndex;
        }
    }

    public void OnItemRelease()
    {
        // Clear references / unsubscribe before the row goes back to the pool
        this.nameLabel.SetText(string.Empty);
    }

    public void SetItemSelection(bool inIsSelected)
    {
        this.selectionHighlight.enabled = inIsSelected;
    }

    public RectTransform GetItemTransform() => this.rowTransform;
    public uint GetItemId() => this.boundId;
    public int GetItemIndex() => this.boundIndex;
}
```

#### Used By
- [CustomScrollView](#custom-scroll-view) — row prefab
- [CustomGridView](#custom-grid-view) — cell prefab
- [CustomTreeView](#custom-tree-view) — row prefab (via `TreeViewItemBase`, which already implements `IItem`)
- [CustomDropdown](#custom-dropdown) — item prefab and `LabelBehaviour`

---

### Custom Button

#### Replaces
Unity's Button and Unity's Toggle

#### Premise
Unity's Button uses UnityEvents for callbacks, which have performance overhead and are harder to track in code. CustomButton uses System.Action events for better performance and clearer code flow. Toggle behaviour was folded into the same component — flip the IsTogglable flag and the button retains a persistent on/off state, removing the need for a separate Toggle class. It also introduces a lockable state for scenarios where you want buttons to remain interactive but trigger different behavior (like showing unlock requirements).

#### Key Features
- **Action events** - Uses System.Action instead of UnityEvents for better performance
- **Toggle mode** - When `isSelectable` is true, the button persists in the Selected state until clicked again
- **Input control** - When `isInputToggleable` is false, player clicks can no longer un-toggle the button while programmatic `SetSelected(bool)` still works
- **Lockable state** - Can be locked while remaining interactive. Configured in the Inspector; read-only at runtime
- **Integrated with CustomInteractable** - Inherits all 6 states and transition types
- **Easier debugging** - Action callbacks are easier to track in code

#### Variables
- **isLocked** - **Read-only at runtime.** When true, the button triggers `onLockedClick` instead of `onClick`. Set via the Inspector field only — there is no public setter
- **isSelectable** - Read/write. When true, the button behaves as a toggle (persists in Selected state until clicked again). Setting it to false while the button is selected deselects it immediately
- **isInputToggleable** - **Inspector-only, no public accessor.** Only meaningful when `isSelectable` is true. When false, player clicks can no longer un-toggle the button — only `SetSelected(bool)` can
- **isSelected** - Read-only, inherited from CustomInteractable. True when the button is currently in the Selected state. Write it with `SetSelected(bool)`

**Events:**
- **onClick** - Triggered when the button is clicked (not locked). For togglable buttons, fires on every state change — read `isSelected` or subscribe to `onSelectedChanged` for the new state
- **onLockedClick** - Triggered when button is clicked while locked
- **Note:** both are public fields rather than C# `event`s, so assigning with `=` replaces every existing subscriber. Always use `+=` / `-=`

#### Implementation
Use as a drop-in replacement for either Unity's Button or Toggle. Add to a GameObject, configure visuals, set `isSelectable` based on whether you need a persistent on/off state, and subscribe to events in code.

```csharp
[SerializeField] private CustomButton confirmButton;
[SerializeField] private CustomButton soundToggle;

void Start()
{
    confirmButton.onClick += ProcessConfirmation;
    confirmButton.onLockedClick += ShowRequirementWarning;

    // soundToggle has isSelectable = true in the inspector
    soundToggle.onClick += HandleSoundToggled;

    // Restore the saved state programmatically — this works even when
    // isInputToggleable is false in the inspector
    soundToggle.SetSelected(PlayerPrefs.GetInt("Sound", 1) == 1);
}

void OnDestroy()
{
    confirmButton.onClick -= ProcessConfirmation;
    confirmButton.onLockedClick -= ShowRequirementWarning;
    soundToggle.onClick -= HandleSoundToggled;
}

void HandleSoundToggled()
{
    // onClick fires after the toggle flips, so isSelected is already the new state
    UpdateSoundSettings(soundToggle.isSelected);
}

void CheckRequirements()
{
    // isLocked is read-only at runtime — gate the button with interactable instead
    confirmButton.SetInteractable(PlayerMeetsRequirements());
}
```

---

### Custom Input Field Extension

#### Original
None - extends TMP_InputField compatibility

#### Premise
TMP_InputField derives from Unity's original Selectable class rather than CustomInteractable. Since the entire TMP_InputField is tightly coupled to Unity's Selectable implementation, completely rewriting it would be impractical and maintenance-heavy. This extension provides a lightweight bridge that connects TMP_InputField to the custom event system without modifying the core input field behavior.

#### Key Features
- **Seamless integration** - Links TMP_InputField to CustomEventSystem
- **No behavior changes** - TMP_InputField works exactly as before
- **Minimal overhead** - Simple extension script with no performance impact
- **Easy to use** - Just add the component

#### Variables
No additional variables - works with existing TMP_InputField variables

#### Implementation
Simply add the CustomInputFieldExtension script to any GameObject that has a TMP_InputField component. The extension automatically handles integration with the custom event system.

```csharp
// No code needed - just add the component in inspector
// TMP_InputField events and behavior work normally
```

---

### Custom Scroll View

#### Replaces
Unity's ScrollRect

#### Premise
Unity's ScrollRect requires instantiating all items upfront, which causes significant performance problems with large datasets or frequently changing data. Every item exists in memory and the scene hierarchy, even if not visible. CustomScrollView solves this with a data-driven approach and object pooling - only visible items are instantiated and items are reused as you scroll. The trade-off is single-axis scrolling only.

#### Key Features
- **Object pooling** - Only visible items are instantiated, reused as you scroll
- **Constant memory** - Memory usage doesn't scale with data size
- **Data-driven** - Feed it data instead of pre-instantiating GameObjects
- **Automatic management** - Handles item creation, recycling, and positioning
- **Selection support** - Single or multi-item selection modes

**Performance Comparison:**

| Unity ScrollRect | Custom ScrollView |
|-----------------|-------------------|
| Instantiates all items upfront | Only renders visible items |
| Memory scales with data size | Constant memory footprint |
| No built-in pooling | Automatic object pooling |
| Supports both axes | Single axis only |

#### Variables
- **ItemPrefab** - The prefab template for scroll view items
- **IsSingleItemSelection** - When true, only one item selectable at a time. When false, multiple items can be selected
- **ScrollViewAxis** - Scroll direction (Horizontal or Vertical)
- **Content** - The RectTransform container for items (standard ScrollRect variable)
- **Viewport** - The visible area RectTransform (standard ScrollRect variable)
- **Scrollbar** - Optional scrollbar (only one - matches scroll axis)

**Events:**
- **onSelectionChanged** - `Action<IdentifiableData, bool>` fired whenever an item's selection state changes. The bool is the new state. Fires once per id flip — switching selection in single-selection mode produces two callbacks (the old id with `false`, the new id with `true`)
- **onItemCancelled** - Fired when a cancel input is received on any item

**Selection API:**
- **SetSelectedItem(uint id, bool isSelected, bool invokeCallback = true)** - Programmatically select or deselect by data id. Honors `IsSingleItemSelection`: selecting in single-selection mode automatically deselects whatever else is selected. Selection is gated by `CustomButton.isSelectable` when the active item is a CustomButton — non-selectable buttons silently refuse selection. Safe to call for ids whose row is currently pooled (off-screen): the selection state is stored by id and the visual is reapplied when the row is re-bound
- **SetSelectedItem(int index, bool isSelected, bool invokeCallback = true)** - Same as above, addressed by position in the data list. Out-of-range indices are ignored
- **invokeCallback** - Pass `false` to update selection state and item visuals *without* firing `onSelectionChanged`. The suppression covers the whole call, including the implicit deselection of the previously selected id in single-selection mode. Use it to sync the view to external state without re-entering your own handler
- **IsSelected(uint id)** - Returns whether the id is currently in the selection set
- **GetSelectedIds()** - Snapshot of all selected ids. In single-selection mode, length is 0 or 1
- **GetSelectedItems()** - Snapshot of all selected `IdentifiableData` instances
- **Listener safety:** if an `onSelectionChanged` handler throws, the internal re-entry guard stays latched and every subsequent `SetSelectedItem` call silently no-ops. Keep listeners exception-safe

#### Setup

**Structure:**
```
GameObject (CustomScrollView)
├── Viewport (RectTransform + Mask)
│   └── Content (RectTransform)
│       └── [Items spawned dynamically]
└── Scrollbar (Optional - matches scroll axis)
```

**Steps:**
1. Create standard ScrollRect structure (Viewport → Content)
2. Replace ScrollRect script with CustomScrollView script
3. Remove scrollbar for unused axis:
   - Vertical scrolling → remove horizontal scrollbar
   - Horizontal scrolling → remove vertical scrollbar
4. Create item prefab:
   - The prefab's script must implement [IItem](#iitem-interface)
   - Add LayoutElement component to control sizing
   - Set anchors to stretch perpendicular to scroll axis:
      - **Vertical scroll** → Stretch horizontally (anchors: left=0, right=1)
      - **Horizontal scroll** → Stretch vertically (anchors: top=1, bottom=0)
   - Set pivots to align with start of the item
      - **Vertical scroll** → pivot.y at 1
      - **Horizontal scroll** → pivot.x at 0
5. Assign prefab to ItemPrefab field
6. Set ScrollViewAxis to match scroll direction
7. In code, populate with SetData()

```csharp
public class InventoryUI : MonoBehaviour
{
    [SerializeField] private CustomScrollView scrollView;
    private List<ItemData> inventory = new List<ItemData>();
    
    void PopulateInventory()
    {
        scrollView.SetData(inventory);
        scrollView.onSelectionChanged += HandleSelectionChanged;
    }

    void HandleSelectionChanged(IdentifiableData data, bool isSelected)
    {
        Debug.Log($"{data} is now {(isSelected ? "selected" : "deselected")}");

        // Inspect the full selection at any time
        IdentifiableData[] all = scrollView.GetSelectedItems();
    }

    void SelectFirstProgrammatically()
    {
        // Selects whether or not the row is currently visible
        scrollView.SetSelectedItem(inventory[0].id, true);
    }
}
```

---

### Custom Grid View

#### Replaces
Unity's ScrollRect (for grid layouts)

#### Premise
Unity has no built-in virtualized grid view. The typical approach is a ScrollRect with a GridLayoutGroup, which requires instantiating every item upfront — with large datasets this causes severe performance and memory problems. CustomGridView solves this with the same data-driven, object-pooling approach as CustomScrollView, but extended to two dimensions. Only the cells within the visible viewport are instantiated, and items are reused as you scroll in any direction. The trade-off is fixed uniform cell size.

#### Key Features
- **2D virtualization** - Only visible cells are active, pooled and reused on both axes simultaneously
- **Constant memory** - Memory usage is proportional to viewport size, not data size
- **Data-driven** - Feed a flat or 2D list; the grid handles all layout
- **Flexible origin** - Grid can grow from any corner (TopLeft, TopRight, BottomLeft, BottomRight)
- **Dual scrollbar support** - Independent horizontal and vertical scrollbars with individual visibility modes

**Performance Comparison:**

| ScrollRect + GridLayoutGroup | Custom Grid View |
|-----------------------------|------------------|
| Instantiates all items upfront | Only renders visible cells |
| Memory scales with data size | Constant memory footprint |
| No built-in pooling | Automatic object pooling |
| Single axis scrolling | Both axes simultaneously |
| Layout driven by LayoutGroup | Manual layout, no LayoutGroup overhead |

#### Variables
- **ItemPrefab** - The prefab template for grid cells. Pivot must match the chosen GridOriginPosition
- **ItemsPerRow** - Number of columns. Rows grow automatically with data
- **ItemSpacing** - Horizontal and vertical gap between cells
- **GridOrigin** - The corner the grid grows from. Pivot of content RectTransform and item prefab must match:

| GridOriginPosition | Content & Item Pivot |
|-------------------|----------------------|
| TopLeft | (0, 1) |
| TopRight | (1, 1) |
| BottomLeft | (0, 0) |
| BottomRight | (1, 0) |

- **IsSingleItemSelection** - When true, only one cell selectable at a time. When false, multiple cells can be selected
- **Content** - The RectTransform container for items
- **Viewport** - The visible area RectTransform
- **HorizontalScrollbar** - Optional horizontal scrollbar
- **VerticalScrollbar** - Optional vertical scrollbar

**Events:**
- **onItemCancelled** - Triggered when a cancel input is received on any item
- **onSelectionChanged** - `Action<IdentifiableData, bool>` fired whenever a cell's selection state changes. The bool is the new state. In single-selection mode, switching from one cell to another produces two callbacks (old id `false`, new id `true`)
- **onValueChanged** - Triggered when scroll position changes, passes normalized position as Vector2

**Selection API:**
- **SetSelectedItem(uint id, bool isSelected, bool invokeCallback = true)** - Programmatically select or deselect by data id. Honors `IsSingleItemSelection`: selecting in single-selection mode automatically deselects whatever else is selected. Selection is gated by `CustomButton.isSelectable` when the active cell is a CustomButton — non-selectable buttons silently refuse selection. Safe to call for ids whose cell is currently pooled (off-screen): the state is stored by id and the visual is reapplied when the cell is re-bound
- **SetSelectedItem(int index, bool isSelected, bool invokeCallback = true)** - Same as above, addressed by position in the flat data list. Out-of-range indices are ignored
- **invokeCallback** - Pass `false` to update selection state and cell visuals *without* firing `onSelectionChanged`. The suppression covers the whole call, including the implicit deselection of the previously selected id in single-selection mode. Use it to sync the view to external state without re-entering your own handler
- **IsSelected(uint id)** - Returns whether the id is currently in the selection set
- **GetSelectedIds()** - Snapshot of all selected ids. In single-selection mode, length is 0 or 1
- **GetSelectedItems()** - Snapshot of all selected `IdentifiableData` instances
- **Listener safety:** if an `onSelectionChanged` handler throws, the internal re-entry guard stays latched and every subsequent `SetSelectedItem` call silently no-ops. Keep listeners exception-safe

#### Setup

**Structure:**
```
GameObject (CustomGridView)
├── Viewport (RectTransform + Mask)
│   └── Content (RectTransform)
│       └── [Cells spawned dynamically]
├── HorizontalScrollbar (Optional)
└── VerticalScrollbar (Optional)
```

**Steps:**
1. Create a standard ScrollRect structure (Viewport → Content)
2. Add the CustomGridView component — do **not** add a GridLayoutGroup
3. Set Content and Viewport anchor/pivot to match the intended GridOriginPosition (e.g. TopLeft → anchor and pivot both at (0,1))
4. Create item prefab:
    - The prefab's script must implement [IItem](#iitem-interface)
    - Set `sizeDelta` to the desired fixed cell size — this is how the grid measures item dimensions
    - Set pivot to match GridOriginPosition
    - Do **not** use LayoutElement or ContentSizeFitter
5. Assign prefab to ItemPrefab field
6. Set ItemsPerRow and ItemSpacing
7. In code, populate with `SetData()`
```csharp
public class InventoryUI : MonoBehaviour
{
    [SerializeField] private CustomGridView gridView;

    void Start()
    {
        List<IdentifiableData> items = GetInventoryItems();
        gridView.onSelectionChanged += HandleSelectionChanged;
        gridView.SetData(items);
    }

    void OnDestroy()
    {
        gridView.onSelectionChanged -= HandleSelectionChanged;
    }

    // Alternatively, pass a 2D list — column count is inferred from row length
    void PopulateWith2DData()
    {
        List<List<IdentifiableData>> grid = GetItemGrid();
        gridView.SetData(grid);
    }

    void HandleSelectionChanged(IdentifiableData data, bool isSelected)
    {
        Debug.Log($"{data} is now {(isSelected ? "selected" : "deselected")}");
    }
}
```

---

### Custom Tree View

#### Replaces
Unity's ScrollRect (for hierarchical data)

#### Premise
Unity has no built-in tree view. The typical workaround is a ScrollRect with manually instantiated rows and bespoke expand/collapse logic, which doesn't scale and rebuilds everything on every change. CustomTreeView is built on top of CustomScrollView: it owns a tree of `TreeViewData`, derives a flat list of currently visible rows, and forwards that list to the base scroll view so all the pooling, virtualization, and selection machinery is reused. Expanding or collapsing a node re-flattens and re-binds without dropping selection or scroll position.

#### Key Features
- **Inherits CustomScrollView** - All pooling, virtualization, and selection behavior carries over
- **Hierarchical data** - Arbitrary depth via `TreeViewData` parent/child relationships
- **Per-node expansion** - Each node tracks its own `isExpanded` flag
- **Selection survives expand/collapse** - Selected ids are preserved across reflows; ids whose nodes no longer exist are pruned
- **Hidden descendants are addressable** - `SetSelectedItem`, `FindNodeById`, etc. work on collapsed/off-screen nodes because the dictionary holds every node, not just the visible ones
- **Bulk operations** - `ExpandAll`, `CollapseAll`, `ExpandToDepth(n)`
- **Auto-scroll** - `ExpandToNode` / `ScrollToNode` open ancestors then scroll the target into view

#### Variables
Inherits all CustomScrollView variables. Adds:
- **onNodeExpansionChanged** - `Action<TreeViewData, bool>` fired when a node's expansion flag flips. The bool is the new expansion state

**Tree mutation:**
- **AddNode(parent, child)** - Inserts under `parent`. Triggers a reflow only if `parent.isExpanded`
- **RemoveNode(node)** - Removes from the tree. Selection of the removed id (or any descendant id) is dropped on the next reflow
- **GetParentNode(node)** / **GetChildren(node)** / **GetRootNodes()** / **GetVisibleNodes()** - Inspection helpers

**Expansion:**
- **ToggleNodeExpansion(node)** - Flips `isExpanded` and fires `onNodeExpansionChanged`. No-op for leaf nodes
- **ExpandAll()** / **CollapseAll()** - Recursively expand/collapse the entire tree
- **ExpandToDepth(maxDepth)** - Expands nodes whose `depth < maxDepth`, collapses everything deeper
- **ExpandToNode(node)** - Expands every ancestor of `node` so it becomes visible, then scrolls to it
- **ScrollToNode(node, expandToShow=true)** - Scrolls to a node, optionally expanding ancestors first
- **FindNodeById(id)** - Searches the entire tree (visible or not). Returns null if no match
- **IsNodeVisible(node)** - True only if the node is part of the current flattened visible list

**Selection (inherited from CustomScrollView):**
- Same `onSelectionChanged`, `SetSelectedItem`, `IsSelected`, `GetSelectedIds`, `GetSelectedItems`, `IsSingleItemSelection` as CustomScrollView — including the `invokeCallback` parameter on both `SetSelectedItem` overloads
- **Crucial difference:** the data dictionary contains **every** node in the tree, not just the visible ones, so `SetSelectedItem` works for collapsed descendants. The visual is applied when the row scrolls into view (or when an ancestor is expanded)
- A reflow caused by expand/collapse/add/remove preserves the selection set; only ids whose underlying node was removed from the tree are dropped

#### Setup

**Item prefab requirement:**
Tree row prefabs must derive from `TreeViewItemBase` (which itself extends CustomButton and implements [IItem](#iitem-interface)). The base already implements the IItem contract; you only override two tree-specific abstract hooks:
- `SetExpansionState(bool isExpanded, bool hasChildren)` - update arrow/icon visuals
- `SetIndentation(int depth)` - apply per-depth left padding

`TreeViewItemBase` already wires its `onClick` to trigger expansion through CustomTreeView, so a click on the row toggles its node.

**Steps:**
1. Build the same Viewport → Content structure as CustomScrollView
2. Add the **CustomTreeView** component (replaces CustomScrollView on the root)
3. Author an item prefab with a script extending `TreeViewItemBase` and assign it to **ItemPrefab**
4. Build a `TreeViewData` graph in code and call `SetData(roots)`

```csharp
public class FileExplorer : MonoBehaviour
{
    [SerializeField] private CustomTreeView treeView;

    void Start()
    {
        // Build a small hierarchy
        TreeViewData root = new TreeViewData(1, "Project");
        TreeViewData assets = new TreeViewData(2, "Assets");
        TreeViewData scripts = new TreeViewData(3, "Scripts");
        TreeViewData readme = new TreeViewData(4, "README.md");

        root.AddChild(assets);
        assets.AddChild(scripts);
        assets.AddChild(readme);

        List<IdentifiableData> roots = new List<IdentifiableData> { root };
        treeView.SetData(roots);

        treeView.onSelectionChanged += HandleSelectionChanged;
        treeView.onNodeExpansionChanged += HandleExpansion;

        // Selection works on collapsed nodes too — the row will visually update
        // the moment its ancestors are expanded and it scrolls into view.
        treeView.SetSelectedItem(scripts.id, true);

        // Open the path to a node and scroll to it
        treeView.ExpandToNode(readme);
    }

    void HandleSelectionChanged(IdentifiableData data, bool isSelected)
    {
        Debug.Log($"{data} selected: {isSelected}");
    }

    void HandleExpansion(TreeViewData node, bool isExpanded)
    {
        Debug.Log($"{node} {(isExpanded ? "expanded" : "collapsed")}");
    }
}
```

---

### Custom Slider

#### Replaces
Unity's Slider

#### Premise
The main goal was to integrate Slider with CustomInteractable for consistent state management across all UI components, and simplify the GameObject structure. The streamlined setup only requires a handle GameObject and a background image with a material applied - no separate fill area needed.

#### Key Features
- **Simplified structure** - Only needs handle and background
- **Material-based visuals** - Uses shader properties for fill amount
- **CustomInteractable integration** - Full state management support
- **Standard functionality** - All Unity Slider features preserved

#### Variables
- **Axis** - Slider orientation:
   - **Horizontal** - Always goes left to right
   - **Vertical** - Always goes bottom to top
- **min** - Read/write. Minimum slider value. Re-clamps the current value when changed
- **max** - Read/write. Maximum slider value. Re-clamps the current value when changed
- **value** - **Read-only.** Current slider value. Write it with `Set(...)` below
- **normalized** - Read-only. Current value remapped into 0–1 across `min`..`max`
- **stepToInt** / **stepIntSize** - **Inspector-only, no public accessors.** When `stepToInt` is true the value snaps to multiples of `stepIntSize`
- **handleRect** / **fillImage** / **valueText** - **Inspector-only, no public accessors.** The handle transform, the fill image using the slider material, and an optional value readout. `handleRect` may be left empty for a handle-less slider

**Setting the value:**
- **Set(float newValue, bool sendCallback = true)** - Clamps into `min`..`max`, applies stepping, and updates visuals. Pass `false` to move the slider without firing `onValueChanged`
- **SetNormalizedValue(float normalizedValue, bool sendCallback = true)** - Same, addressed as a 0–1 fraction of the range

**Events:**
- **onValueChanged** - `Action<float>` fired when the value changes. The float is the new value. Suppressed when `sendCallback: false` is passed
- **slidingEnded** - `Action` fired when a drag finishes
- **Note:** both are public fields rather than C# `event`s, so assigning with `=` replaces every existing subscriber. Always use `+=` / `-=`

#### Setup

**Steps:**
1. Add CustomSlider script to a GameObject
2. Create background image (either):
   - Add Image component to same GameObject as CustomSlider, or
   - Create child GameObject with Image component
3. Create child GameObject for the handle
4. Apply slider material to background image
5. Assign handle RectTransform to HandleRect field
6. Assign background Image to BackgroundImage field
7. Configure min/max values and axis orientation

```csharp
[SerializeField] private CustomSlider volumeSlider;

void Start()
{
    volumeSlider.onValueChanged += UpdateVolume;

    // value is read-only — restore the saved setting through Set().
    // sendCallback: false keeps this from re-entering UpdateVolume during startup
    volumeSlider.Set(PlayerPrefs.GetFloat("Volume", 0.5f), false);
}

void OnDestroy()
{
    volumeSlider.onValueChanged -= UpdateVolume;
}

void UpdateVolume(float newValue)
{
    AudioListener.volume = newValue;
}
```

---

### Custom Dropdown

#### Replaces
Unity's Dropdown / TMP_Dropdown

#### Premise
Unity's dropdown instantiates all items at once, which is inefficient for large option lists and doesn't support dynamic data well. CustomDropdown introduces two modes: Fixed (for small lists, shows all items) and Dynamic (for large lists, uses scrolling with pooling). Both modes are data-driven - you pass in data rather than manually creating option GameObjects.

#### Key Features
- **Two display modes** - Fixed (all items visible) or Dynamic (scrollable with pooling)
- **Data-driven** - Feed data instead of manually creating items
- **Multi-selection support** - Optional multiple option selection
- **Automatic label updates** - Label displays current selection
- **Pooling in dynamic mode** - Uses CustomScrollView for large lists

**Mode Comparison:**

| Fixed Mode | Dynamic Mode |
|-----------|-------------|
| All items visible | Scrollable content |
| Best for <10 items | Best for 10+ items |
| Simple viewport | Uses CustomScrollView |
| Constant height | Fixed viewport height |

#### Variables
- **HasFixedContent** - When true, displays all items without scrolling. When false, uses scrollable dynamic content
- **MultiOptions** - When true, multiple options can be selected. When false, single selection only
- **LabelBehaviour** - A `MonoBehaviour` assigned in the Inspector whose concrete class must also implement `IItem`. This can be a reused item prefab script or a dedicated label component — either works as long as the same class extends both `MonoBehaviour` and `IItem`. Updates to display current selection in single-option mode only
- **ItemPrefab** - Prefab template for dropdown items
- **DropdownViewport** - Viewport GameObject shown/hidden when dropdown opens/closes

**Selection API:**
- **SetSelectedItem(uint id, bool isSelected, bool invokeCallback = true)** - Programmatically select or deselect an option by data id. Honors `MultiOptions`: selecting in single-option mode automatically deselects whatever else is selected. Works in both fixed and dynamic mode — in dynamic mode it forwards to the backing CustomScrollView
- **SetSelectedItem(int index, bool isSelected, bool invokeCallback = true)** - Same as above, addressed by position in the option list. Out-of-range indices are ignored
- **invokeCallback** - Pass `false` to suppress `onOptionChanged` for the call, including the implicit deselection of the previously selected option in single-option mode. The label, `lastSelectedId` / `lastSelectedIndex` and the collapse-on-select behavior still run, so both modes stay visually identical to a normal selection
- **lastSelectedId** / **lastSelectedIndex** - The most recently selected option's id and index. Updated on selection regardless of `invokeCallback`

**Events:**
- **onOptionChanged** - `Action<uint, bool>` fired whenever an option's selection state changes. The uint is the option's data id, the bool is the new state. Fires once per id flip — switching options in single-option mode produces two callbacks (the old id with `false`, the new id with `true`). Suppressed for programmatic calls that pass `invokeCallback: false`
- Inherits **onFocusedChanged**, **onSelectedChanged**, **onSubmitted** and **onCancelled** from CustomInteractable — these fire for the dropdown control itself, not for its options
- **No open/close event** - Expansion state is driven through `SetDropDownVisibility(bool)` and raises nothing. Poll it or wrap the call if you need to react to it
- **Note:** `onOptionChanged` is a public field rather than a C# `event`, so assigning with `=` replaces every existing subscriber. Always use `+=` / `-=`

#### Setup

**Steps:**
1. Create standard TMP_Dropdown setup
2. Replace TMP_Dropdown script with CustomDropdown
3. Replace Template GameObject structure:
   - **For dynamic:** ScrollView structure (Viewport → Content with CustomScrollView)
   - **For fixed:** Simple Viewport structure (Viewport → Content)
4. Create item prefab:
   - Add LayoutElement component
   - Set anchors to stretch (same rules as CustomScrollView):
      - **Vertical dropdown** → Stretch horizontally
      - **Horizontal dropdown** → Stretch vertically
5. Create or reuse a label component:
    - Create a GameObject to act as the label (e.g. a text + icon display)
    - Add a script that extends `MonoBehaviour` **and** implements [IItem](#iitem-interface)
    - You can reuse the same script used on the item prefab, or write a dedicated one
    - Assign it to **LabelBehaviour** in the Inspector
6. Set HasFixedContent based on expected item count
7. Set MultiOptions based on selection behavior
8. In code, populate with SetData()

```csharp
public class SettingsMenu : MonoBehaviour
{
    [SerializeField] private CustomDropdown resolutionDropdown;

    // SetData takes List<IdentifiableData>, so keep your own id -> payload map
    private Dictionary<uint, Resolution> resolutionsById;

    void Start()
    {
        List<IdentifiableData> options = BuildResolutionOptions(out this.resolutionsById);

        resolutionDropdown.SetData(options);
        resolutionDropdown.onOptionChanged += ApplyResolution;
    }

    void OnDestroy()
    {
        resolutionDropdown.onOptionChanged -= ApplyResolution;
    }

    void ApplyResolution(uint id, bool isSelected)
    {
        // Single-option mode still reports the outgoing option with false — ignore those
        if (!isSelected)
            return;

        if (!this.resolutionsById.TryGetValue(id, out Resolution resolution))
            return;

        Screen.SetResolution(resolution.width, resolution.height, Screen.fullScreen);
    }

    // Restore a saved choice without re-triggering ApplyResolution
    public void ShowSavedResolution(uint savedId)
    {
        resolutionDropdown.SetSelectedItem(savedId, true, false);
    }
}
```

---

### Custom Selector

#### Original
None - new component

#### Premise
Unity's UI system lacks a built-in component for simple left-right or up-down option navigation, a pattern commonly used in modern game interfaces (graphics settings, difficulty selection, etc.). CustomSelector fills this gap with increase/decrease buttons and a display showing the current selection.

#### Key Features
- **Simple navigation** - Increase/decrease buttons for stepping through options
- **Configurable orientation** - Horizontal or vertical layout
- **Loop support** - Optional wraparound from last to first option
- **Data-driven** - Feed it options like other custom components
- **Automatic display** - Updates text to show current selection

#### Variables
- **Axis** - Navigation direction:
   - **Horizontal** - Right increases, left decreases
   - **Vertical** - Up increases, down decreases
- **Loopable** - When true, wraps from last to first and vice versa. When false, stops at boundaries
- **DecreaseButton** - Button that decreases selection index (previous option)
- **IncreaseButton** - Button that increases selection index (next option)
- **DisplayText** - Component displaying the current selection. Typed as `CustomLocalizableText` when the Unity Localization package is present, otherwise `TMP_Text`

**Option management:**
- **SetOptions(List&lt;string&gt;)** / **SetOptions(List&lt;LocalizedString&gt;)** - Replaces all options. The `LocalizedString` overload exists only when the Unity Localization package is present
- **AddOption(string)** / **AddOption(LocalizedString)** - Appends one option and returns its index
- **RemoveOption(int index)** - Removes the option at that index
- **ClearOptions()** - Removes every option
- **SetSelectedItem(int index)** - Displays the option at that index

**Events:**
- **onIndexChanged** - `Action<int>` fired when the selection index changes. The int is the new index
- **Note:** `onIndexChanged` is a public field rather than a C# `event`, so assigning with `=` replaces every existing subscriber. Always use `+=` / `-=`

#### Setup

**Steps:**
1. Create GameObject and add CustomSelector script
2. Create two child GameObjects with CustomButton components:
   - Decrease button (left/down arrow)
   - Increase button (right/up arrow)
3. Create child GameObject with TextMeshPro component for display
4. Assign button references to DecreaseButton and IncreaseButton
5. Assign text reference to DisplayText
6. Set Axis (Horizontal/Vertical)
7. Set Loopable (true/false)
8. In code, populate options with SetOptions()

```csharp
public class GraphicsSettings : MonoBehaviour
{
    [SerializeField] private CustomSelector qualitySelector;

    // SetOptions takes a List, not an array
    private List<string> qualityLevels = new List<string> { "Low", "Medium", "High", "Ultra" };

    void Start()
    {
        qualitySelector.SetOptions(this.qualityLevels);
        qualitySelector.onIndexChanged += ApplyQualitySettings;
    }

    void OnDestroy()
    {
        qualitySelector.onIndexChanged -= ApplyQualitySettings;
    }

    void ApplyQualitySettings(int index)
    {
        QualitySettings.SetQualityLevel(index);
    }
}
```

---

### Custom Localizable Text

#### Replaces
Unity's TextMeshProUGUI (when localization is needed)

#### Premise
Unity's Localization package typically requires pairing a TextMeshProUGUI with a separate LocalizeStringEvent component to bind a LocalizedString. This doubles the component count on every label and forces all localization wiring to live on a sibling component. CustomLocalizableText merges the two: it extends TextMeshProUGUI directly and owns its LocalizedString, so a single component handles both rendering and localization. The component is also resilient to mixing literal and localized values — setting a raw string drops any active localized reference so the next refresh cannot overwrite the value.

#### Key Features
- **Single component** - Renders text and resolves a LocalizedString without a separate LocalizeStringEvent
- **Lifecycle-managed** - Subscribes to `LocalizedString.StringChanged` on enable, unsubscribes on disable and destroy
- **Literal/localized switching** - `SetText(string)` drops the localized reference; `SetText(LocalizedString)` re-binds and refreshes
- **Editor preview** - `OnValidate` resolves the current entry against the active locale so the label looks correct in the scene view without entering play mode
- **Conditional compilation** - Entire localization surface is gated by `UNITY_LOCALIZATION`; falls back to plain TextMeshProUGUI otherwise

#### Variables
- **stringReference** - The bound LocalizedString. Read-only externally; mutate it through the API below

**API:**
- **SetText(string value)** - Display a literal, non-localized string. Drops any active localized reference so the localizer cannot overwrite the value on the next refresh or re-enable
- **SetText(LocalizedString value)** - Bind to a LocalizedString. Registers the change handler (if active and enabled) and refreshes immediately
- **SetTable(string tableReference)** - Set the table on the current `stringReference`. Lazy-creates one if absent and re-registers the change handler so an empty-to-populated transition takes effect
- **SetEntry(string entryName)** - Set the entry on the current `stringReference`. Lazy-creates one if absent and re-registers the change handler so an empty-to-populated transition takes effect
- **RefreshString()** - Force the localized string to regenerate. Use after mutating `LocalizedString.Arguments` or local variables the entry depends on

#### Setup

**Steps:**
1. Ensure `UNITY_LOCALIZATION` is added to Scripting Define Symbols (see [Localization Support](#localization-support))
2. Add the CustomLocalizableText component to a GameObject — it replaces TextMeshProUGUI, do not add both
3. Either:
    - Assign a Localized String reference in the Inspector, or
    - Bind one at runtime via `SetText` / `SetTable` / `SetEntry`

```csharp
public class GreetingLabel : MonoBehaviour
{
    [SerializeField] private CustomLocalizableText label;
    [SerializeField] private LocalizedString welcomeMessage;

    void Start()
    {
        // Bind to a serialized LocalizedString
        this.label.SetText(welcomeMessage);
    }

    void ShowPlayerName(string playerName)
    {
        // Literal value — clears any active localized binding
        this.label.SetText(playerName);
    }

    void SwitchEntry()
    {
        // Reuse the current table, just change the entry
        this.label.SetEntry("greeting_returning_player");
        this.label.RefreshString();
    }
}
```

---

## Editor Extensions

### Color Drawer

#### Original
None - custom Unity Editor extension

#### Premise
When copying hex color codes from design applications like Figma, colors appear incorrectly in Unity projects using linear color space. This happens because design tools use gamma color space, but Unity's color picker only shows hex codes in the project's current color space. This creates a frustrating workflow issue where designers' colors don't match in-engine.

#### Key Features
- **Dual hex inputs** - Separate fields for linear and gamma hex codes
- **Automatic conversion** - Handles color space conversion automatically
- **Figma compatibility** - Gamma input matches Figma hex codes exactly
- **Universal application** - Works on all Color properties automatically

#### Variables
No variables - this is an editor-only enhancement that adds UI elements to Unity's inspector

#### Implementation
Automatic - all Color fields in the Inspector will display enhanced inputs with both linear and gamma hex code fields. No setup required. Simply paste Figma hex codes into the gamma field for accurate color matching.

---

### Auto-Display System

#### Original
None - custom editor framework

#### Premise
Creating custom editors for derived UI components typically requires repetitive boilerplate code to display all serialized properties. This system automatically detects and displays all properties from child classes with proper formatting, while still allowing developers to override display logic for specific properties when needed.

#### Key Features
- **Automatic property detection** - Displays all serialized properties from derived classes
- **Proper formatting** - Automatic headers and organization
- **Selective override** - Exclude specific properties for custom display logic
- **Reduced maintenance** - No need to manually update editor code when adding properties
- **Consistent styling** - Uniform appearance across all custom editors

#### Variables
**In Custom Editors:**
- **fieldsToExcludeFromAutoDisplay** - List of property names to exclude from automatic display

#### Implementation

**For standard use** - No implementation needed. Custom editors automatically display all properties.

**For custom property display:**
```csharp
public class MyCustomEditor : CustomInteractableEditor
{
    protected override void OnEnable()
    {
        base.OnEnable();
        // Exclude properties you want to draw manually
        fieldsToExcludeFromAutoDisplay.Add("myCustomProperty");
        fieldsToExcludeFromAutoDisplay.Add("anotherProperty");
    }

    public override void OnInspectorGUI()
    {
        base.OnInspectorGUI();
        
        // Draw excluded properties with custom logic
        SerializedProperty prop = serializedObject.FindProperty("myCustomProperty");
        if (someCondition)
        {
            EditorGUILayout.PropertyField(prop);
        }
        
        serializedObject.ApplyModifiedProperties();
    }
}
```

**Reference:** See `CustomDropdownEditor` for a complete example implementation.

---

### Nameable Elements Attribute

#### Original
None - custom property attribute and editor drawer

#### Premise
Unity's default array and list inspectors label every entry as "Element 0", "Element 1", and so on, which becomes unreadable as soon as the collection holds structured data. `NameableElementsAttribute` replaces those labels with a value pulled from a child property of each element - so a list of styles shows the style name, a list of items shows the item id, and a list of object references shows the referenced asset/component name.

#### Key Features
- **One attribute, no per-type drawer** - tag any serialized list/array field and every element gets a meaningful label
- **Auto-detection** - when no property name is given, the drawer searches a priority list of fallback names: `name`, `label`, `title`, `type`, `id` (first match wins)
- **Explicit override** - pass a property name to force a specific source: `[NameableElements("style")]`
- **Two render paths**:
   - **Object reference elements** (e.g. `Graphic[]`, ScriptableObject references) - flat `ObjectField` whose label is the referenced object's name; no foldout, no empty expand state
   - **Struct/class elements** - foldout whose label is the resolved value, with all child fields drawn underneath
- **Recursive resolution** - if the resolved property is itself a `[Serializable]` struct/class, the drawer drills into it with the same fallback names, so nested labels work without extra configuration
- **Supported leaf types** - `String`, `ObjectReference`, `Enum`, `Integer`, `Float`, `Boolean`. Anything else triggers the recursive search.

#### Variables
- **propertyName** *(constructor argument)* - Optional. Name of the child property whose value should be used as the label. When omitted, the fallback list is searched instead

#### Implementation

**Auto-detect** - element type contains one of `name` / `label` / `title` / `type` / `id`:
```csharp
[SerializeField, NameableElements]
private MyStyleEntry[] entries;
```

**Explicit property name** - element type has a specific field you want as the label:
```csharp
[SerializeField, NameableElements("style")]
private CustomInteractableTargetsStyles[] targetsStyles;
```

**Object reference array** - each element labels itself by the referenced object's name:
```csharp
[SerializeField, NameableElements]
private Graphic[] targetedGraphic;
```

When no name can be resolved (unassigned reference, missing property, unsupported type), the drawer falls back to Unity's default label ("Element X" or the field's display name).

---

### Inline List Attribute

#### Original
None - custom property attribute and editor drawer

#### Premise
Unity's default array and list inspector wraps the collection in a framed box with a separate header and footer, and removes only the selected element through the footer button. `InlineListAttribute` draws the collection inline at full inspector width, keeps the familiar editing tools and puts the remove button next to each element, so deleting one entry is a single click.

#### Key Features
- **Collection-level attribute** - derives from `PropertyCollectionAttribute`, so the drawer receives the whole list/array, not each element
- **Collapse/expand** - header foldout bound to the collection's expanded state
- **Fast count change** - size field in the header; it is delayed, so typing `100` resizes once on confirm
- **Reorder** - drag handle on each element
- **Remove per element** - `-` button on the right of every row, removes immediately (object reference slots are removed, not just nulled)
- **Add at the end** - `+` button below the last element; like Unity's default, the new element copies the last one
- **Optional element naming** - the same label resolution as [Nameable Elements Attribute](#nameable-elements-attribute) (explicit property or fallback names `name`, `label`, `title`, `type`, `id`), turned on by a constructor argument
- **Cannot be stacked with `[NameableElements]`** - Unity runs only one drawer per field, so naming is built into this attribute instead
- **Not applied by custom editors that build their own `ReorderableList`** for the field - the field has to be drawn through `PropertyField` or the default inspector

#### Variables
- **nameableElements** *(constructor argument)* - Optional. `true` enables element naming with the fallback name search
- **nameProperty** *(constructor argument)* - Optional. Name of the child property used as the element label; enables naming on its own

#### Implementation

**Plain inline list**:
```csharp
[SerializeField, InlineList]
private int[] numbers;
```

**Inline list with automatic naming** - fallback names, or the object's name for references:
```csharp
[SerializeField, InlineList(true)]
private List<Graphic> graphics;
```

**Inline list with explicit naming property**:
```csharp
[SerializeField, InlineList("style")]
private CustomInteractableTargetsStyles[] targetsStyles;
```

**Reference:** See `Examples/Scripts/InlineListExample.cs`.

---

## Localization Support

### Premise
The entire framework is designed to work seamlessly with Unity's Localization package. All text-based components support LocalizeStringEvent properties when localization is enabled, allowing for easy internationalization of your UI.

### Key Features
- Full Unity Localization package compatibility
- Auto-registration of localizable properties
- Optional - works with or without localization enabled
- No performance impact when disabled

### Variables
When enabled, all text components gain:
- **LocalizeStringEvent** - Serialized property for localization binding

### Setup

1. Install Unity's Localization package from Package Manager
2. Add `UNITY_LOCALIZATION` to Scripting Define Symbols:
   - Navigate to: Project Settings → Player → Other Settings → Scripting Define Symbols
   - Add the symbol and apply changes
3. Recompile scripts
4. LocalizeStringEvent properties will appear in component inspectors
5. Auto-register script handles the rest automatically

---

## Troubleshooting

### Localization properties not showing

**Solution:** Add `UNITY_LOCALIZATION` to Scripting Define Symbols in Project Settings → Player → Other Settings, then recompile.

### ScrollView items not appearing

**Checklist:**
- Is the item prefab's anchor set to stretch on the correct axis?
   - Vertical scroll = stretch horizontally
   - Horizontal scroll = stretch vertically
- Does the prefab have a LayoutElement component?
- Have you called `SetData()` with your data collection?
- Is the ScrollViewAxis parameter set correctly?

### Buttons not responding to input

**Solution:** Ensure the CustomEventSystem script is attached to your EventSystem GameObject.

### Animation transition not playing

**Checklist:**
- Is there an `Animator` component on the same GameObject with a controller assigned?
- Is the Unity Animation module (`com.unity.modules.animation`) present in `Packages/manifest.json`?
- Do the trigger names in TransitionTriggersBlock match the Animator parameter names exactly?
- Are other scripts setting triggers on the same Animator? Only the last trigger fired by CustomInteractable is reset, so external trigger writes can interfere with the transition.

### Navigation not working with custom components

**Solution:** Custom navigation only works with CustomInteractable-derived components. If mixing with Unity's default UI, you may need to use Unity's standard EventSystem for those elements.

### Colors look wrong when pasting from Figma

**Solution:** Use the Color Drawer's gamma hex input field instead of the linear hex input. The gamma values will match what you see in Figma.

### Dropdown not closing after selection

**Solution:** Ensure the DropdownViewport reference is properly assigned in the inspector. The viewport GameObject must be active for the dropdown to detect clicks outside.

### Selector buttons not working

**Solution:** Verify that DecreaseButton and IncreaseButton references are assigned and that the buttons have CustomButton components, not Unity's default Button.

---

## Performance Tips

- **ScrollView:** Use CustomScrollView for lists with 20+ items to take advantage of pooling
- **Dropdown:** Use dynamic mode for dropdowns with 10+ options
- **Events:** Action events are more performant than UnityEvents - this is why CustomButton uses them
- **Materials:** When using material transitions, cache material instances to avoid runtime allocation
- **Data updates:** Batch data updates to ScrollView/Dropdown instead of updating individual items

---

## Acknowledgments

Built to extend and enhance Unity's UI system for production-scale projects. Special thanks to the Unity community for feedback and contributions.

---

## Note

You can contact me with any idea, improvements, question, problems or any think else, if I'll be around I'll be happy to help or here your thoughts.  
THANK YOU <3  
