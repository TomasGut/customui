/*
 * CustomUI
 * ©Tomas Gut, 2025, All rights reserved.
 */

using UnityEngine;

using CustomUI.Core;
using CustomUI.Data;

namespace CustomUI.Components
{
    public partial class CustomScrollView
    {
        private bool isVertical;
        private int startIndex;
        private int endIndex;
        private float itemSize;

        private float contentLength
        {
            get
            {
                int count = this.dataList.Count;
                if (count <= 0)
                    return 0f;
                return count * this.itemSize + (count - 1) * this.itemsSpacing;
            }
        }

        /// <summary>
        /// Viewport length along the scroll axis, measured on demand.
        /// </summary>
        /// <remarks>
        /// A scrollbar set to AutoHideAndExpandViewport hands the viewport rect to the layout system,
        /// so it reads 0 until the first rebuild. Caching it in Awake would collapse the visible
        /// range down to the buffer size.
        /// </remarks>
        private float viewportLength
        {
            get
            {
                EnsureLayoutHasRebuilt();
                return (this.axisTypeValue == AxisType.Vertical)
                        ? this.viewRect.rect.height : this.viewRect.rect.width;
            }
        }

        /// <summary>
        /// Items needed to cover the viewport plus the buffer. Derived per read, so a resized
        /// viewport is picked up immediately.
        /// </summary>
        private int visibleCount
        {
            get
            {
                // itemSize stays 0 until a prefab is assigned, so guard the divide
                if (this.itemSize <= 0)
                    return 0;

                return Mathf.CeilToInt(this.viewportLength / this.itemSize) + VISIBLE_ITEMS_BUFFER;
            }
        }

        protected virtual IItem InstantiateNewItem()
        {
            RectTransform go = Instantiate(this.itemPrefabValue, this.contentValue);
            go.gameObject.SetActive(false);
            IItem item = go.GetComponent<IItem>();

            if (object.ReferenceEquals(item, null))
            {
                Debug.LogError($"Item prefab must implement IScrollItem. Prefab: {this.itemPrefabValue.name}");
                Destroy(go);
                return null;
            }

            CustomInteractable interactable = item as CustomInteractable;

            if (!object.ReferenceEquals(interactable, null))
            {
                interactable.onFocusedChanged += this.InteractableFocused;
                interactable.onCancelled += this.ItemCancelled;
                interactable.onSelectedChanged += this.OnItemSelectedChanged;
            }

            return item;
        }

        private void UpdatePrefabSize(RectTransform newPrefab)
        {
            this.itemPrefabValue = newPrefab;
            this.itemSize = this.isVertical ? this.itemPrefabValue.sizeDelta.y : this.itemPrefabValue.sizeDelta.x;

            if (this.itemSize <= 0)
            {
                this.itemSize = DEFAULT_ITEM_SIZE;
            }
        }

        /// <summary>
        /// Resizes the content rect along the scroll axis to fit every item.
        /// </summary>
        private void UpdateContentSize()
        {
            if (object.ReferenceEquals(this.contentValue, null))
                return;

            Vector2 size = this.contentValue.sizeDelta;
            if (this.axisTypeValue == AxisType.Vertical)
            {
                size.y = this.contentLength;
            }
            else
            {
                size.x = this.contentLength;
            }

            this.contentValue.sizeDelta = size;
        }

        /// <summary>
        /// Repositions every active item against the data index it is about to hold (inStartIndex + i).
        /// Run after building the pool or resizing the viewport.
        /// </summary>
        private void UpdateItemPositions(int inStartIndex)
        {
            int count = this.activeItems.Count;
            for (int i = 0; i < count; ++i)
            {
                int dataIndex = inStartIndex + i;
                RectTransform rt = this.activeItems[i].GetItemTransform();

                if (object.ReferenceEquals(rt, null))
                    continue;

                SetItemAnchoredPosition(rt, dataIndex);
            }
        }

        /// <summary>
        /// Derives the visible index range from the current content position and repools around it.
        /// </summary>
        private void RefreshActiveFromContent()
        {
            if (object.ReferenceEquals(this.contentValue, null) || this.dataList.Count == 0 || this.itemSize <= 0)
                return;

            float cachedContentLength = this.contentLength;
            float cachedViewportLength = this.viewportLength;

            float offset = this.isVertical ? this.contentValue.anchoredPosition.y : -this.contentValue.anchoredPosition.x;
            float maxOffset = Mathf.Max(0f, cachedContentLength - cachedViewportLength);
            offset = Mathf.Clamp(offset, 0f, maxOffset);

            float partSize = this.itemSize + this.itemsSpacing;
            int firstVisible = Mathf.FloorToInt(offset / partSize);
            int lastVisible = Mathf.Min(this.dataList.Count - 1, firstVisible + Mathf.CeilToInt(cachedViewportLength / partSize));

            // One item of lead-in at the start, so an item entering from that edge is already bound.
            // The end needs none, lastVisible is a ceil and already overshoots by up to one item.
            int newStartIndex = Mathf.Max(0, firstVisible - 1);
            int newEndIndex = Mathf.Min(this.dataList.Count - 1, lastVisible);

            if (newStartIndex == this.startIndex && newEndIndex == this.endIndex)
                return;

            this.startIndex = newStartIndex;
            this.endIndex = newEndIndex;

            RemoveInvisibleItems(newStartIndex, newEndIndex);
            AddVisibleItems(newStartIndex, newEndIndex);
        }

        private void RemoveInvisibleItems(int newStartIndex, int newEndIndex)
        {
            for (int i = this.activeItems.Count - 1; i >= 0; i--)
            {
                int index = this.activeItems[i].GetItemIndex();

                if (index >= newStartIndex && index <= newEndIndex)
                    continue;

                ReturnItemToPool(this.activeItems[i]);
            }
        }

        private void AddVisibleItems(int newStartIndex, int newEndIndex)
        {
            if (this.dataList == null || this.dataList.Count == 0)
                return;

            int activeCount = this.activeItems.Count;
            int currentStart = activeCount > 0 ? this.activeItems[0].GetItemIndex()
                                                            : int.MaxValue;
            int currentEnd = activeCount > 0 ? this.activeItems[activeCount - 1].GetItemIndex()
                                                        : int.MinValue;

            // A scroll only ever grows the range at one end, so fill from that end and leave
            // the already bound items alone. An empty pool is the one case that fills both.
            if (activeCount == 0)
            {
                for (int i = newStartIndex; i <= newEndIndex; i++)
                {
                    AddItemToActive(i);
                }
            }
            else if (newStartIndex < currentStart)
            {
                for (int i = currentStart - 1; i >= newStartIndex; i--)
                {
                    AddItemToActive(i);
                }
            }
            else if (newEndIndex > currentEnd)
            {
                for (int i = currentEnd + 1; i <= newEndIndex; i++)
                {
                    AddItemToActive(i);
                }
            }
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

            int removeIndex = this.activeItems.IndexOf(item);
            if (removeIndex >= 0)
            {
                this.activeItems.RemoveAt(removeIndex);
            }

            this.inactivePool.Enqueue(item);

            if (removeIndex < 0)
                return;

            int lowerNeighbourIndex = removeIndex - 1;
            int upperNeighbourIndex = removeIndex;

            if (lowerNeighbourIndex >= 0)
            {
                UpdateNavigationReferencesAt(lowerNeighbourIndex);
            }
            if (upperNeighbourIndex < this.activeItems.Count)
            {
                UpdateNavigationReferencesAt(upperNeighbourIndex);
            }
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

            int insertIndex = 0;
            int currentActiveCount = this.activeItems.Count;
            while (insertIndex < currentActiveCount && this.activeItems[insertIndex].GetItemIndex() < dataIndex)
            {
                insertIndex++;
            }

            this.activeItems.Insert(insertIndex, item);

            if (!object.ReferenceEquals(rt, null) && insertIndex + 1 < this.activeItems.Count)
            {
                RectTransform nextRt = this.activeItems[insertIndex + 1].GetItemTransform();
                if (!object.ReferenceEquals(nextRt, null))
                {
                    rt.SetSiblingIndex(nextRt.GetSiblingIndex());
                }
            }

            for (int i = insertIndex - 1; i <= insertIndex + 1; i++)
            {
                UpdateNavigationReferencesAt(i);
            }
        }

        /// <summary>
        /// Places and sizes a pooled item at the slot its data index occupies.
        /// </summary>
        private void SetItemAnchoredPosition(RectTransform rt, int dataIndex)
        {
            if (object.ReferenceEquals(rt, null))
                return;

            float pos = dataIndex * (this.itemSize + this.itemsSpacing);
            if (this.isVertical)
            {
                rt.anchoredPosition = new Vector2(0, -pos);
                rt.sizeDelta = new Vector2(0, this.itemSize);
            }
            else
            {
                rt.anchoredPosition = new Vector2(pos, 0);
                rt.sizeDelta = new Vector2(this.itemSize, 0);
            }
        }
    }
}
