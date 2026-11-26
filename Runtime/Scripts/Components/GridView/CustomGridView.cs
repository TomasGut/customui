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
    public enum GridOriginPosition
    {
        TopLeft,
        TopRight,
        BottomLeft,
        BottomRight,
    }

    [SelectionBase]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    [AddComponentMenu("Custom UI/Custom Grid View")]
    public partial class CustomGridView : UIBehaviour
    {
        [SerializeField] private RectTransform itemPrefabValue;

        [Tooltip("Number of columns in the grid.")]
        [SerializeField] private int itemsPerRow = 3;
        [SerializeField] private GridOriginPosition gridOriginValue;

        [Tooltip("Horizontal and vertical spacing between items.")]
        [SerializeField] private Vector2 itemSpacingValue = Vector2.zero;

        public Action onItemCancelled;
        public Action<IdentifiableData, bool> onSelectionChanged;

        public RectTransform itemPrefab
        {
            get => this.itemPrefabValue;
            set => UpdatePrefabSize(value);
        }

        /// <summary>Column count, clamped to at least 1. Rows grow with the data.</summary>
        public int columnCount
        {
            get => this.itemsPerRow;
            set => this.itemsPerRow = Mathf.Max(1, value);
        }

        public Vector2 itemSpacing
        {
            get => this.itemSpacingValue;
            set => this.itemSpacingValue = value;
        }

        /// <summary>
        /// Corner the grid grows from. The item prefab's pivot has to match, or items land offset:
        /// TopLeft=(0,1)  TopRight=(1,1)  BottomLeft=(0,0)  BottomRight=(1,0).
        /// </summary>
        public GridOriginPosition gridOrigin
        {
            get => this.gridOriginValue;
            set => this.gridOriginValue = value;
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

            InitItemSize();
        }

        protected override void Start()
        {
            base.Start();

            // Prewarm enough items for the visible cells plus their one-cell buffer
            int visibleRows = Mathf.CeilToInt(this.viewportSize.y / Mathf.Max(1f, this.rowStride)) + VISIBILITY_BUFFER;
            int visibleCols = Mathf.CeilToInt(this.viewportSize.x / Mathf.Max(1f, this.colStride)) + VISIBILITY_BUFFER;

            for (int i = 0; i < visibleRows * visibleCols; i++)
            {
                IItem item = InstantiateNewItem();
                if (!object.ReferenceEquals(item, null))
                {
                    this.inactivePool.Enqueue(item);
                }
            }
        }

        /// <summary>
        /// Replaces the data from a flat list, wrapped at the current <see cref="columnCount"/>.
        /// Clears any selection.
        /// </summary>
        public virtual void SetData(List<IdentifiableData> newData)
        {
            if (newData == null || newData.Count == 0)
                return;

            // Copy into our own list, so neither side can mutate the other's data afterwards
            this.dataList.Clear();
            this.dataList.AddRange(newData);

            this.dataDictionary.Clear();
            for (int i = 0; i < this.dataList.Count; i++)
            {
                this.dataDictionary.Add(this.dataList[i].id, this.dataList[i]);
            }
            this.selectedIds.Clear();

            RebuildGrid();
        }

        /// <summary>
        /// Replaces the data from rows of items. The first row sets the column count, and the rest
        /// are flattened into it, so a shorter row pulls the next row's items up into its gap.
        /// </summary>
        public virtual void SetData(List<List<IdentifiableData>> newData)
        {
            if (newData == null || newData.Count == 0)
                return;

            this.itemsPerRow = Mathf.Max(1, newData[0]?.Count ?? this.itemsPerRow);

            List<IdentifiableData> flat = new List<IdentifiableData>(newData.Count * this.itemsPerRow);
            foreach (List<IdentifiableData> row in newData)
            {
                if (row == null)
                    continue;
                flat.AddRange(row);
            }

            SetData(flat);
        }

        /// <summary>Drops all data and destroys the active items. Pooled items survive.</summary>
        public void Clear()
        {
            this.dataList.Clear();
            this.dataDictionary.Clear();
            this.selectedIds.Clear();

            foreach (IItem item in this.activeItems)
            {
                RectTransform rt = item.GetItemTransform();
                if (!object.ReferenceEquals(rt, null))
                {
                    Destroy(rt.gameObject);
                }
            }

            this.activeItems.Clear();
            UpdateContentSize();
        }

        /// <summary>Active item holding this flat data index. Null while the cell is pooled.</summary>
        public IItem FindActiveItemByDataIndex(int dataIndex)
        {
            foreach (IItem item in this.activeItems)
            {
                if (item.GetItemIndex() == dataIndex)
                    return item;
            }

            return null;
        }

        /// <summary>Active item holding this data id. Null while the cell is pooled.</summary>
        public IItem FindActiveItemById(uint id)
        {
            foreach (IItem item in this.activeItems)
            {
                if (item.GetItemId() == id)
                    return item;
            }

            return null;
        }

        /// <summary>Snapshot of the active items, in data order.</summary>
        public IItem[] GetAllActiveItems() => this.activeItems.ToArray();

        /// <summary>Active item at a position in the active list, not a data index.</summary>
        public IItem GetActiveItem(int index)
        {
            if (index < 0 || index >= this.activeItems.Count)
                return null;
            return this.activeItems[index];
        }

        /// <summary>How many cells are currently bound and visible.</summary>
        public int GetActiveItemCount() => this.activeItems.Count;

        /// <summary>
        /// Hook that runs after every bind. Override to push extra state into the item.
        /// </summary>
        protected virtual void OnItemBound(IItem item)
        {
        }
    }
}
