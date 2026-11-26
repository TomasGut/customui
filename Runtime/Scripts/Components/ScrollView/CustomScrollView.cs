/*
 * CustomUI
 * ©Tomas Gut, 2025, All rights reserved.
 */

using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.EventSystems;

using CustomUI.Core;
using CustomUI.Data;

namespace CustomUI.Components
{
    /// <summary>
    /// Virtualized scrolling list. Holds the data and the item pool; the scrolling itself,
    /// selection and navigation live in the other parts of this partial class.
    /// </summary>
    [SelectionBase]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    [AddComponentMenu("Custom UI/Custom Scroll view")]
    public partial class CustomScrollView : UIBehaviour
    {
        [SerializeField] private RectTransform itemPrefabValue;
        [SerializeField] private float itemsSpacing;
        [SerializeField] private AxisType axisTypeValue = AxisType.Vertical;

        public Action onItemCancelled;
        public Action<IdentifiableData, bool> onSelectionChanged;

        public RectTransform itemPrefab
        {
            get => this.itemPrefabValue;
            set => UpdatePrefabSize(value);
        }

        protected List<IdentifiableData> dataList;
        protected Dictionary<uint, IdentifiableData> dataDictionary;
        protected List<IItem> activeItems;
        protected Queue<IItem> inactivePool;

        protected override void Awake()
        {
            base.Awake();

            this.dataList = new List<IdentifiableData>();
            this.dataDictionary = new Dictionary<uint, IdentifiableData>();
            this.activeItems = new List<IItem>();
            this.inactivePool = new Queue<IItem>();
            this.selectedIds = new HashSet<uint>();

            this.isVertical = this.axisTypeValue == AxisType.Vertical;

            // Item size comes from the prefab, so without one there is nothing to measure yet
            if (object.ReferenceEquals(this.itemPrefabValue, null))
                return;

            UpdatePrefabSize(this.itemPrefabValue);
        }

        protected override void Start()
        {
            base.Start();

            // Prewarm the pool. visibleCount recomputes on every read, so hoist it out of the loop
            int prewarmCount = this.visibleCount;
            for (int i = 0; i < prewarmCount; ++i)
            {
                IItem item = InstantiateNewItem();

                if (object.ReferenceEquals(item, null))
                    continue;

                this.inactivePool.Enqueue(item);
            }
        }

        public bool ContainsItem(IItem item) => this.activeItems.Contains(item);

        /// <summary>
        /// Replaces the whole data set and rebuilds the pool to cover the viewport plus its buffer.
        /// </summary>
        public virtual void SetData(List<IdentifiableData> newData)
        {
            if (newData == null || newData.Count == 0)
                return;

            // Copy into our own list, so neither side can mutate the other's data afterwards
            this.dataList.Clear();
            this.dataList.AddRange(newData);

            this.dataDictionary.Clear();
            int dataCount = this.dataList.Count;
            for (int i = 0; i < dataCount; i++)
            {
                this.dataDictionary.Add(this.dataList[i].id, this.dataList[i]);
            }
            this.selectedIds.Clear();
            this.startIndex = 0;

            for (int i = this.activeItems.Count - 1; i >= 0; i--)
            {
                ReturnItemToPool(this.activeItems[i]);
            }

            // Bind the first screenful. dataCount is at least 1, the empty case returned above
            int createCount = Mathf.Clamp(this.visibleCount, 1, dataCount);
            for (int i = 0; i < createCount; ++i)
            {
                if (this.inactivePool.Count == 0)
                {
                    IItem item = InstantiateNewItem();

                    if (object.ReferenceEquals(item, null))
                        continue;

                    this.inactivePool.Enqueue(item);
                }

                IItem activeItem = this.inactivePool.Dequeue();
                RectTransform activeRt = activeItem.GetItemTransform();
                if (!object.ReferenceEquals(activeRt, null))
                {
                    activeRt.gameObject.SetActive(true);
                }
                this.activeItems.Add(activeItem);
                activeItem.OnItemSet(this.dataList[i], i);
                activeItem.SetItemSelection(this.selectedIds.Contains(this.dataList[i].id));
                OnItemBound(activeItem);
            }

            UpdateContentSize();
            UpdateItemPositions(0); // initial layout of pooled items
            RefreshActiveFromContent(); // bind first chunk and update navigation

            // The loop above binds without touching navigation, and RefreshActiveFromContent only
            // rewires items it adds or removes. When both ranges already match it removes nothing,
            // leaving reused items pointing at their old neighbours, so relink everything here.
            int activeItemCount = this.activeItems.Count;
            for (int i = 0; i < activeItemCount; i++)
            {
                UpdateNavigationReferencesAt(i);
            }
        }

        /// <summary>
        /// Drops all data and destroys every item, active and pooled alike.
        /// </summary>
        public void Clear()
        {
            this.dataList.Clear();
            this.dataDictionary.Clear();
            this.selectedIds.Clear();

            int activeCount = this.activeItems.Count;
            for (int i = 0; i < activeCount; i++)
            {
                IItem item = this.activeItems[i];
                if (item == null)
                    continue;

                RectTransform rt = item.GetItemTransform();
                if (object.ReferenceEquals(rt, null))
                    continue;

                Destroy(rt.gameObject);
            }
            this.activeItems.Clear();

            while (this.inactivePool.Count > 0)
            {
                IItem pooledItem = this.inactivePool.Dequeue();
                if (pooledItem == null)
                    continue;

                RectTransform rt = pooledItem.GetItemTransform();
                if (object.ReferenceEquals(rt, null))
                    continue;

                Destroy(rt.gameObject);
            }

            UpdateContentSize();
        }

        /* Helper functions */

        public int GetDataIndex(IdentifiableData item) => this.dataList.IndexOf(item);

        /// <summary>
        /// Active item at a position in the active list, not a data index. Null when out of range
        /// </summary>
        public IItem GetActiveItem(int index)
        {
            if (index < 0 || index >= this.activeItems.Count)
                return null;

            return this.activeItems[index];
        }

        /// <summary>
        /// How many items are currently bound and visible
        /// </summary>
        public int GetActiveItemCount()
        {
            return this.activeItems.Count;
        }

        /// <summary>
        /// Active item holding this data id. Null while the row is pooled
        /// </summary>
        public IItem FindActiveItemById(uint id)
        {
            int count = this.activeItems.Count;
            for (int i = 0; i < count; i++)
            {
                if (this.activeItems[i].GetItemId() == id)
                    return this.activeItems[i];
            }
            return null;
        }

        /// <summary>
        /// Active item holding this data index. Null while the row is pooled
        /// </summary>
        public IItem FindActiveItemByDataIndex(int dataIndex)
        {
            int count = this.activeItems.Count;
            for (int i = 0; i < count; i++)
            {
                if (this.activeItems[i].GetItemIndex() == dataIndex)
                    return this.activeItems[i];
            }
            return null;
        }

        /// <summary>
        /// Snapshot of the active items, in data order
        /// </summary>
        public IItem[] GetAllActiveItems()
        {
            return this.activeItems.ToArray();
        }

        /// <summary>
        /// True while this item is bound rather than sitting in the pool
        /// </summary>
        public bool IsItemActive(IItem item)
        {
            return this.activeItems.Contains(item);
        }

        /// <summary>
        /// Lowest-indexed active item, null when nothing is bound
        /// </summary>
        public IItem GetFirstActiveItem()
        {
            return this.activeItems.Count > 0 ? this.activeItems[0] : null;
        }

        /// <summary>
        /// Highest-indexed active item, null when nothing is bound
        /// </summary>
        public IItem GetLastActiveItem()
        {
            int count = this.activeItems.Count;
            return count > 0 ? this.activeItems[count - 1] : null;
        }

        /// <summary>
        /// Active item matching the EventSystem's current selection, null if that is elsewhere
        /// </summary>
        public IItem GetFocusedItem()
        {
            GameObject selectedGO = EventSystem.current?.currentSelectedGameObject;
            if (selectedGO == null)
                return null;

            int count = this.activeItems.Count;
            for (int i = 0; i < count; i++)
            {
                RectTransform rt = this.activeItems[i].GetItemTransform();
                if (rt != null && rt.gameObject == selectedGO)
                    return this.activeItems[i];
            }

            return null;
        }

        /// <summary>
        /// Re-binds active items to their current data, without moving or repooling them.
        /// </summary>
        /// <param name="startActiveIndex">Position in the active list to rebuild from, to the end.</param>
        /// <returns>False when that position is out of range, so nothing was rebuilt.</returns>
        public virtual bool RebuildActiveItems(int startActiveIndex = 0)
        {
            if (this.dataList == null || startActiveIndex < 0 || startActiveIndex >= this.activeItems.Count)
                return false;

            int count = this.activeItems.Count;
            for (int i = startActiveIndex; i < count; i++)
            {
                IItem item = this.activeItems[i];
                int dataIndex = item.GetItemIndex();
                IdentifiableData data = this.dataList[dataIndex];

                item.OnItemSet(data, dataIndex);
                item.SetItemSelection(this.selectedIds.Contains(data.id));
                OnItemBound(item);
            }
            return true;
        }

        /// <summary>
        /// Hook that runs after every bind. Override to push extra state into the item
        /// </summary>
        protected virtual void OnItemBound(IItem item)
        {
        }
    }
}
