/*
 * CustomUI
 * ©Tomas Gut, 2025, All rights reserved.
 */

using UnityEngine;

using CustomUI.Core;
using CustomUI.Data;

namespace CustomUI.Components
{
    public partial class CustomGridView
    {
        private const int VISIBILITY_BUFFER = 1;

        private Vector2 itemSize;

        // Visible range per axis, kept so a scroll that stays inside it skips the repool entirely
        private int startRowIndex = -1;
        private int endRowIndex = -1;
        private int startColIndex = -1;
        private int endColIndex = -1;

        private int totalRows => Mathf.CeilToInt((float)(this.dataList?.Count ?? 0) / Mathf.Max(1, this.itemsPerRow));

        private int totalCols => this.itemsPerRow;
        private int occupiedCols => this.dataList == null || this.dataList.Count == 0
                                    ? 0 : Mathf.Min(this.dataList.Count, this.totalCols);

        private float rowStride => this.itemSize.y + this.itemSpacingValue.y;
        private float colStride => this.itemSize.x + this.itemSpacingValue.x;

        /// <summary>
        /// Viewport size, measured on demand.
        /// </summary>
        /// <remarks>
        /// An expanding scrollbar hands the viewport rect to the layout system, so it reads 0 until
        /// the first rebuild. Caching it in Start would prewarm an empty pool.
        /// </remarks>
        private Vector2 viewportSize
        {
            get
            {
                EnsureLayoutHasRebuilt();
                return new Vector2(this.viewRect.rect.width, this.viewRect.rect.height);
            }
        }

        private Vector2 contentSize2D => new Vector2(
            this.occupiedCols * this.itemSize.x + Mathf.Max(0, this.occupiedCols - 1) * this.itemSpacingValue.x,
            this.totalRows * this.itemSize.y + Mathf.Max(0, this.totalRows - 1) * this.itemSpacingValue.y);

        // Which edges the grid grows from, derived from the chosen origin corner
        private bool isLeftOrigin => this.gridOriginValue == GridOriginPosition.TopLeft
                                     || this.gridOriginValue == GridOriginPosition.BottomLeft;

        private bool isTopOrigin => this.gridOriginValue == GridOriginPosition.TopLeft
                                    || this.gridOriginValue == GridOriginPosition.TopRight;

        /// <summary>
        /// Distance scrolled away from the origin column edge. Positive whichever edge that is,
        /// so the range maths does not need to branch on the origin.
        /// </summary>
        private float ScrollOffsetX => this.isLeftOrigin ? -this.contentValue.anchoredPosition.x
                                                        : this.contentValue.anchoredPosition.x;

        /// <summary>
        /// Distance scrolled away from the origin row edge. Positive whichever edge that is,
        /// so the range maths does not need to branch on the origin.
        /// </summary>
        private float ScrollOffsetY => this.isTopOrigin ? this.contentValue.anchoredPosition.y
                                                        : -this.contentValue.anchoredPosition.y;

        /// <summary>
        /// Inverse of ScrollOffsetX/Y: turns the positive offsets back into a content anchoredPosition.
        /// </summary>
        private Vector2 ScrollOffsetToAnchoredPosition(float offsetX, float offsetY) => new Vector2(
                                                                                    this.isLeftOrigin ? -offsetX : offsetX,
                                                                                    this.isTopOrigin ? offsetY : -offsetY);

        private int GetRowIndex(int dataIndex) => dataIndex / Mathf.Max(1, this.itemsPerRow);
        private int GetColIndex(int dataIndex) => dataIndex % Mathf.Max(1, this.itemsPerRow);

        private int DataIndexFromCell(int row, int col) => row * this.itemsPerRow + col;

        private Vector2 ComputeItemAnchoredPosition(int dataIndex)
        {
            int row = GetRowIndex(dataIndex);
            int col = GetColIndex(dataIndex);

            // Signs flip with the origin corner, so cells always march outward from it
            float x = this.isLeftOrigin ? col * this.colStride : -col * this.colStride;
            float y = this.isTopOrigin ? -row * this.rowStride : row * this.rowStride;
            return new Vector2(x, y);
        }

        private void SetItemAnchoredPosition(RectTransform rt, int dataIndex)
        {
            if (object.ReferenceEquals(rt, null))
                return;
            rt.anchoredPosition = ComputeItemAnchoredPosition(dataIndex);
        }

        private void RebuildGrid()
        {
            // -1 can never match a real range, so the RefreshActiveFromContent below cannot early-out
            this.startRowIndex = -1;
            this.endRowIndex = -1;
            this.startColIndex = -1;
            this.endColIndex = -1;

            var snapshot = new System.Collections.Generic.List<IItem>(this.activeItems);
            foreach (IItem item in snapshot)
            {
                ReturnItemToPool(item);
            }

            UpdateContentSize();
            RefreshActiveFromContent();
        }

        private void RefreshActiveFromContent()
        {
            if (object.ReferenceEquals(this.contentValue, null) || this.dataList.Count == 0
                                                                || this.rowStride <= 0 || this.colStride <= 0)
                return;

            Vector2 vpSize = this.viewportSize;
            Vector2 cSize = this.contentSize2D;

            // Origin-aware helpers keep both offsets positive, so the row and column maths stays uniform
            float offsetX = Mathf.Clamp(this.ScrollOffsetX, 0f, Mathf.Max(0f, cSize.x - vpSize.x));
            float offsetY = Mathf.Clamp(this.ScrollOffsetY, 0f, Mathf.Max(0f, cSize.y - vpSize.y));

            // Epsilon keeps a cell that ends exactly on the viewport edge from counting as visible
            int firstVisibleRow = Mathf.Max(0, Mathf.FloorToInt((offsetY - this.itemSize.y) / this.rowStride) + 1);
            int lastVisibleRow = Mathf.Min(this.totalRows - 1, Mathf.FloorToInt((offsetY + vpSize.y - 0.0001f) / this.rowStride));

            int firstVisibleCol = Mathf.Max(0, Mathf.FloorToInt((offsetX - this.itemSize.x) / this.colStride) + 1);
            int lastVisibleCol = Mathf.Min(this.totalCols - 1, Mathf.FloorToInt((offsetX + vpSize.x - 0.0001f) / this.colStride));


            // One cell of lead-in on every edge, so a cell scrolling in is already bound
            int newStartRow = Mathf.Max(0, firstVisibleRow - VISIBILITY_BUFFER);
            int newEndRow = Mathf.Min(this.totalRows - 1, lastVisibleRow + VISIBILITY_BUFFER);
            int newStartCol = Mathf.Max(0, firstVisibleCol - VISIBILITY_BUFFER);
            int newEndCol = Mathf.Min(this.totalCols - 1, lastVisibleCol + VISIBILITY_BUFFER);

            if (newStartRow == this.startRowIndex && newEndRow == this.endRowIndex
                && newStartCol == this.startColIndex && newEndCol == this.endColIndex)
                return;

            this.startRowIndex = newStartRow;
            this.endRowIndex = newEndRow;
            this.startColIndex = newStartCol;
            this.endColIndex = newEndCol;

            RemoveInvisibleItems(newStartRow, newEndRow, newStartCol, newEndCol);
            AddVisibleItems(newStartRow, newEndRow, newStartCol, newEndCol);
        }

        private void RemoveInvisibleItems(int newStartRow, int newEndRow, int newStartCol, int newEndCol)
        {
            for (int i = this.activeItems.Count - 1; i >= 0; i--)
            {
                int idx = this.activeItems[i].GetItemIndex();
                int row = GetRowIndex(idx);
                int col = GetColIndex(idx);

                bool rowVisible = row >= newStartRow && row <= newEndRow;
                bool colVisible = col >= newStartCol && col <= newEndCol;

                if (rowVisible && colVisible)
                    continue;

                ReturnItemToPool(this.activeItems[i]);
            }
        }

        private void AddVisibleItems(int newStartRow, int newEndRow, int newStartCol, int newEndCol)
        {
            if (this.dataList == null || this.dataList.Count == 0)
                return;

            for (int row = newStartRow; row <= newEndRow; row++)
            {
                for (int col = newStartCol; col <= newEndCol; col++)
                {
                    int dataIndex = DataIndexFromCell(row, col);
                    if (dataIndex >= this.dataList.Count)
                        continue;
                    if (IsDataIndexActive(dataIndex))
                        continue;

                    AddItemToActive(dataIndex);
                }
            }
        }

        private bool IsDataIndexActive(int dataIndex)
        {
            foreach (IItem item in this.activeItems)
            {
                if (item.GetItemIndex() == dataIndex)
                    return true;
            }

            return false;
        }

        private void AddItemToActive(int dataIndex)
        {
            if (dataIndex < 0 || dataIndex >= this.dataList.Count)
                return;

            IItem item;
            if (this.inactivePool.Count > 0)
            {
                item = this.inactivePool.Dequeue();
            }
            else
            {
                item = InstantiateNewItem();
                if (object.ReferenceEquals(item, null))
                    return;
            }

            RectTransform rt = item.GetItemTransform();
            if (!object.ReferenceEquals(rt, null))
            {
                rt.gameObject.SetActive(true);
                SetItemAnchoredPosition(rt, dataIndex);
            }

            IdentifiableData data = this.dataList[dataIndex];
            item.OnItemSet(data, dataIndex);
            item.SetItemSelection(this.selectedIds.Contains(data.id));
            OnItemBound(item);

            // activeItems stays sorted by data index, callers rely on that ordering
            int insertAt = this.activeItems.Count;
            for (int i = 0; i < this.activeItems.Count; i++)
            {
                if (this.activeItems[i].GetItemIndex() <= dataIndex)
                    continue;

                insertAt = i;
                break;
            }

            this.activeItems.Insert(insertAt, item);
        }

        private void ReturnItemToPool(IItem item)
        {
            if (item == null)
                return;

            RectTransform rt = item.GetItemTransform();
            if (!object.ReferenceEquals(rt, null))
            {
                rt.gameObject.SetActive(false);
            }

            item.OnItemRelease();
            this.activeItems.Remove(item);
            this.inactivePool.Enqueue(item);
        }

        protected virtual IItem InstantiateNewItem()
        {
            RectTransform itemObject = Instantiate(this.itemPrefabValue, this.contentValue);
            itemObject.gameObject.SetActive(false);
            IItem item = itemObject.GetComponent<IItem>();

            if (object.ReferenceEquals(item, null))
            {
                Debug.LogError($"[CustomGridView] Item prefab must implement IScrollItem. Prefab: {this.itemPrefabValue.name}");
                Destroy(itemObject.gameObject);
                return null;
            }

            CustomInteractable interactable = item as CustomInteractable;
            if (!object.ReferenceEquals(interactable, null))
            {
                interactable.onFocusedChanged += OnInteractableFocused;
                interactable.onCancelled += OnItemCancelled;
                interactable.onSelectedChanged += OnItemSelectedChanged;
            }

            return item;
        }

        private void InitItemSize()
        {
            if (object.ReferenceEquals(this.itemPrefabValue, null))
                return;
            UpdatePrefabSize(this.itemPrefabValue);
        }

        private void UpdatePrefabSize(RectTransform newPrefab)
        {
            this.itemPrefabValue = newPrefab;
            this.itemSize = this.itemPrefabValue.sizeDelta;
            if (this.itemSize.x <= 0)
            {
                this.itemSize.x = 50f;
            }
            if (this.itemSize.y <= 0)
            {
                this.itemSize.y = 50f;
            }
        }

        private void UpdateContentSize()
        {
            if (object.ReferenceEquals(this.contentValue, null))
                return;

            this.contentValue.sizeDelta = this.contentSize2D;
        }
    }
}
