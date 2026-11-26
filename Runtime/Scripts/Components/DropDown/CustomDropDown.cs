/*
 * Custom UI
 * ©Tomas Gut, 2025, All rights reserved.
 */

using System.Collections.Generic;
using System.Collections;
using System;

using UnityEngine;
using UnityEngine.EventSystems;

using CustomUI.Core;
using CustomUI.Data;

namespace CustomUI.Components
{
    [RequireComponent(typeof(RectTransform))]
    [AddComponentMenu("Custom UI/Custom Dropdown")]
    public class CustomDropdown : CustomInteractable, IPointerClickHandler
    {
        [SerializeField] private MonoBehaviour labelBehaviour;
        [SerializeField] private bool multiOptions;
        [SerializeField] private bool hasFixedContent;
        [SerializeField] private RectTransform itemPrefab;
        [SerializeField] private RectTransform dropdownViewport;
        [SerializeField] private RectTransform fixedContent;
        [SerializeField] private CustomScrollView scrollContent;

        public Action<uint, bool> onOptionChanged;
        
        public uint lastSelectedId { get; private set; }
        public int lastSelectedIndex { get; private set; }

        private RectTransform rootCanvasTrans;
        private IItem label;
        private bool isVisible;
        private float itemHeight;
        private List<IdentifiableData> fixedData;
        private Dictionary<uint, IdentifiableData> fixedDataDictionary;
        private List<IItem> fixedItems;

        private HashSet<uint> fixedSelectedIds;
        private bool isUpdatingSelection;

        // Latched while a caller asked for no callback. The scroll path reaches us through
        // scrollContent.onSelectionChanged, which has to keep firing to refresh the label,
        // so this is what keeps onOptionChanged quiet instead.
        private bool suppressOptionCallback;

        protected override void Awake()
        {
            base.Awake();

            if (this.hasFixedContent)
            {
                this.itemHeight = this.itemPrefab.rect.height;
                this.fixedData = new List<IdentifiableData>();
                this.fixedDataDictionary = new Dictionary<uint, IdentifiableData>();
                this.fixedItems = new List<IItem>();
                this.fixedSelectedIds = new HashSet<uint>();
            }
            else
            {
                this.scrollContent.isSingleItemSelection = !this.multiOptions;
                this.scrollContent.itemPrefab = this.itemPrefab;
                this.scrollContent.onSelectionChanged += OnValueUpdated;
                this.scrollContent.onItemCancelled += ItemCancelled;
            }

            this.label = this.labelBehaviour as IItem;

            Canvas parentCanvas = GetComponentInParent<Canvas>();
            if (!object.ReferenceEquals(parentCanvas, null))
            {
                this.rootCanvasTrans = parentCanvas.rootCanvas.transform as RectTransform;
            }
        }

        protected override void Start()
        {
            base.Start();

            StartCoroutine(StartRoutine());
        }

        private IEnumerator StartRoutine()
        {
            yield return null;

            SetDropDownVisibility(false);
        }

        public void SetData(List<IdentifiableData> newData)
        {
            if (this.hasFixedContent)
            {
                this.fixedData = newData;
                this.fixedDataDictionary.Clear();
                int count = this.fixedData.Count;
                for (int i = 0; i < count; i++)
                {
                    IdentifiableData entry = this.fixedData[i];
                    this.fixedDataDictionary.Add(entry.id, entry);
                }

                // Fixed content is one item per option, so drop the leftovers before repopulating
                for (int i = this.fixedItems.Count - 1; i >= count; i--)
                {
                    Destroy(this.fixedItems[i].GetItemTransform().gameObject);
                    this.fixedItems.RemoveAt(i);
                }

                PopulateFixedDropdown();
            }
            else
            {
                this.scrollContent.SetData(newData);
            }
        }

        public override void Submit()
        {
            base.Submit();

            SetDropDownVisibility(!this.isVisible);
        }

        public override void Cancel()
        {
            base.Cancel();

            SetDropDownVisibility(false);
        }

        /// <summary>
        /// Drops every option and resets the last-selected tracking
        /// </summary>
        public void Clear()
        {
            if (this.hasFixedContent)
            {
                this.fixedData.Clear();
                this.fixedDataDictionary.Clear();
                this.fixedSelectedIds.Clear();

                // Fixed items are not pooled, so they have to be destroyed outright
                for (int i = this.fixedItems.Count - 1; i >= 0; i--)
                {
                    Destroy(this.fixedItems[i].GetItemTransform().gameObject);
                }
                this.fixedItems.Clear();
                this.lastSelectedId = 0;
                this.lastSelectedIndex = 0;
            }
            else
            {
                this.scrollContent.Clear();
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            SetDropDownVisibility(!this.isVisible);
        }

        public void SetDropDownVisibility(bool newIsVisible)
        {
            this.isVisible = newIsVisible;

            if (this.isVisible)
            {
                CustomEventSystem.onNewInteractableFocused += CheckForFocusClose;
            }
            else
            {
                CustomEventSystem.onNewInteractableFocused -= CheckForFocusClose;
            }

            //UiSystem.ActivateBlocker(isVisible, () => SetDropDownVisibility(false));
            this.dropdownViewport.gameObject.SetActive(newIsVisible);
            this.dropdownViewport.SetParent(newIsVisible ? this.rootCanvasTrans : this.transform);
        }

        /// <summary>
        /// Selects or deselects an option by data id. Without <see cref="multiOptions"/> selecting
        /// one clears the rest. Dynamic dropdowns hand this to
        /// <see cref="CustomScrollView.SetSelectedItem(uint,bool,bool)"/>.
        /// </summary>
        /// <param name="invokeCallback">False still updates the label, visibility and last-selected
        /// tracking, but fires no <see cref="onOptionChanged"/> - neither for this option nor for
        /// ones cleared alongside it.</param>
        public void SetSelectedItem(uint id, bool isIdSelected, bool invokeCallback = true)
        {
            if (!this.hasFixedContent)
            {
                // Let the scroll view raise its event, OnValueUpdated needs it to refresh the label.
                // The latch is what keeps onOptionChanged quiet.
                this.suppressOptionCallback = !invokeCallback;
                this.scrollContent.SetSelectedItem(id, isIdSelected);
                this.suppressOptionCallback = false;
                return;
            }

            if (this.isUpdatingSelection)
                return;

            if (!this.fixedDataDictionary.ContainsKey(id))
                return;

            bool isCurrentlySelected = this.fixedSelectedIds.Contains(id);
            if (isCurrentlySelected == isIdSelected)
                return;

            this.isUpdatingSelection = true;

            if (isIdSelected && !this.multiOptions)
            {
                DeselectAllExcept(id, invokeCallback);
            }

            if (isIdSelected)
            {
                this.fixedSelectedIds.Add(id);
            }
            else
            {
                this.fixedSelectedIds.Remove(id);
            }

            IItem item = FindFixedItemById(id);
            if (!object.ReferenceEquals(item, null))
            {
                item.SetItemSelection(isIdSelected);
            }

            if (this.fixedDataDictionary.TryGetValue(id, out IdentifiableData data))
            {
                OnValueUpdated(data, isIdSelected, invokeCallback);
            }

            this.isUpdatingSelection = false;
        }

        /// <summary>
        /// Same, addressed by index in the option list. Routes through the id overload, or the scroll
        /// view's own index overload, so every selection rule still applies.
        /// </summary>
        public void SetSelectedItem(int index, bool isIndexSelected, bool invokeCallback = true)
        {
            if (!this.hasFixedContent)
            {
                // Same latch dance as the id overload above
                this.suppressOptionCallback = !invokeCallback;
                this.scrollContent.SetSelectedItem(index, isIndexSelected);
                this.suppressOptionCallback = false;
                return;
            }

            if (index < 0 || index >= this.fixedData.Count)
                return;

            SetSelectedItem(this.fixedData[index].id, isIndexSelected, invokeCallback);
        }

        private void OnFixedItemSelectedChanged(bool selected, CustomInteractable interactableItem)
        {
            if (this.isUpdatingSelection)
                return;

            IItem item = interactableItem as IItem;
            if (object.ReferenceEquals(item, null))
                return;

            SetSelectedItem(item.GetItemId(), selected);
        }

        private void DeselectAllExcept(uint exceptId, bool invokeCallback)
        {
            if (this.fixedSelectedIds.Count == 0)
                return;

            uint[] currentSelected = new uint[this.fixedSelectedIds.Count];
            this.fixedSelectedIds.CopyTo(currentSelected);

            for (int i = 0; i < currentSelected.Length; i++)
            {
                uint otherId = currentSelected[i];
                if (otherId == exceptId)
                    continue;

                this.fixedSelectedIds.Remove(otherId);

                IItem otherItem = FindFixedItemById(otherId);
                if (!object.ReferenceEquals(otherItem, null))
                {
                    otherItem.SetItemSelection(false);
                }

                if (this.fixedDataDictionary.TryGetValue(otherId, out IdentifiableData otherData))
                {
                    OnValueUpdated(otherData, false, invokeCallback);
                }
            }
        }

        private IItem FindFixedItemById(uint id)
        {
            int count = this.fixedItems.Count;
            for (int i = 0; i < count; i++)
            {
                if (this.fixedItems[i].GetItemId() == id)
                    return this.fixedItems[i];
            }
            return null;
        }

        /// <summary>
        /// Two argument wrapper subscribed to <see cref="CustomScrollView.onSelectionChanged"/>.
        /// A method group cannot bind to a delegate through optional parameters, so this exists to
        /// fill the third one from the suppression latch.
        /// </summary>
        private void OnValueUpdated(IdentifiableData data, bool isDataSelected)
        {
            OnValueUpdated(data, isDataSelected, !this.suppressOptionCallback);
        }

        private void OnValueUpdated(IdentifiableData data, bool isDataSelected, bool invokeCallback)
        {
            // Single selection mirrors the choice onto the label and collapses.
            // Multi selection leaves the label alone and stays open.
            if (isDataSelected)
            {
                if (!this.multiOptions)
                {
                    if (!object.ReferenceEquals(this.label, null))
                    {
                        int dataIndex = this.hasFixedContent ? this.fixedData.IndexOf(data) : this.scrollContent.GetDataIndex(data);
                        this.label.OnItemSet(data, dataIndex);
                        this.label.SetItemSelection(isDataSelected);
                    }

                    SetDropDownVisibility(false);
                }

                this.lastSelectedId = data.id;
                this.lastSelectedIndex = this.fixedContent ? this.fixedData.IndexOf(data) : this.scrollContent.GetDataIndex(data);
            }
            
            if (invokeCallback)
            {
                this.onOptionChanged?.Invoke(data.id, isDataSelected);
            }
        }

        private void PopulateFixedDropdown()
        {
            int dataCount = this.fixedData.Count;
            float contentWidth = this.fixedContent.sizeDelta.x;

            for (int i = 0; i < dataCount; i++)
            {
                IItem newItem;
                CustomInteractable interactableItem;

                if (i < this.fixedItems.Count)
                {
                    newItem = this.fixedItems[i];
                    interactableItem = newItem as CustomInteractable;
                }
                else
                {
                    newItem = Instantiate(this.itemPrefab, this.fixedContent).GetComponent<IItem>();
                    RectTransform itemTrans = newItem.GetItemTransform();
                    itemTrans.anchoredPosition = new Vector2(0, -i * this.itemHeight);
                    itemTrans.sizeDelta = new Vector2(contentWidth, this.itemHeight);

                    interactableItem = newItem as CustomInteractable;

                    if (!object.ReferenceEquals(interactableItem, null))
                    {
                        interactableItem.onCancelled += ItemCancelled;
                        interactableItem.onSelectedChanged += OnFixedItemSelectedChanged;
                    }

                    this.fixedItems.Add(newItem);
                }

                IdentifiableData data = this.fixedData[i];
                newItem.OnItemSet(data, i);
                newItem.SetItemSelection(this.fixedSelectedIds.Contains(data.id));

                if (object.ReferenceEquals(interactableItem, null) || i == 0)
                    continue;

                CustomInteractable prevItem = this.fixedItems[i - 1] as CustomInteractable;
                prevItem.SetPredefinedInteractable(Vector2.down, interactableItem);
                interactableItem.SetPredefinedInteractable(Vector2.up, prevItem);
            }

            float height = dataCount * this.itemHeight;
            this.dropdownViewport.sizeDelta = new Vector2(contentWidth, height);
        }

        private void CheckForFocusClose(CustomInteractable newFocused)
        {
            IItem item = newFocused as IItem;
            bool itemIsValid = !object.ReferenceEquals(item, null);
            bool isThisDropdownItem = itemIsValid && (this.hasFixedContent ? this.fixedItems.Contains(item) : this.scrollContent.ContainsItem(item));

            if (object.ReferenceEquals(newFocused, this as CustomInteractable) || isThisDropdownItem)
                return;

            SetDropDownVisibility(false);
        }

        private void ItemCancelled()
        {
            SetDropDownVisibility(false);

            CustomEventSystem.current.SetFocus(this);
        }
    }
}
