/*
 * CustomUI
 * ©Tomas Gut, 2025, All rights reserved.
 */

using System.Collections;

using UnityEngine;

using CustomUI.Core;

namespace CustomUI.Components
{
    public partial class CustomGridView
    {
        private Coroutine scrollRoutine;

        /// <summary>
        /// Brings the item at <paramref name="dataIndex"/> fully into view on both axes.
        /// </summary>
        /// <param name="duration">Zero jumps, anything higher animates.</param>
        public void ScrollToDataIndex(int dataIndex, float duration = 0f)
        {
            if (this.dataList == null || this.dataList.Count == 0)
                return;

            dataIndex = Mathf.Clamp(dataIndex, 0, this.dataList.Count - 1);
            ScrollToCell(GetRowIndex(dataIndex), GetColIndex(dataIndex), duration);
        }

        private void OnItemCancelled() => this.onItemCancelled?.Invoke();

        private void OnInteractableFocused(bool isFocused, CustomInteractable focusedItem)
        {
            if (!isFocused)
                return;

            IItem item = focusedItem as IItem;
            if (object.ReferenceEquals(item, null))
                return;

            int dataIndex = item.GetItemIndex();
            int row = GetRowIndex(dataIndex);
            int col = GetColIndex(dataIndex);

            // An item well inside the visible range needs no scrolling, only edge cells do
            bool rowEdge = row <= this.startRowIndex || row >= this.endRowIndex;
            bool colEdge = col <= this.startColIndex || col >= this.endColIndex;

            if (!rowEdge && !colEdge)
                return;

            ScrollToCell(row, col, 0.1f);
        }

        private void ScrollToCell(int row, int col, float duration = 0f)
        {
            if (duration <= 0f)
            {
                ApplyScrollToCell(row, col);
                return;
            }

            if (this.scrollRoutine != null)
            {
                StopCoroutine(this.scrollRoutine);
            }
            this.scrollRoutine = StartCoroutine(ScrollToCellRoutine(row, col, duration));
        }

        private void ApplyScrollToCell(int row, int col)
        {
            if (this.dataList.Count == 0)
                return;

            this.contentValue.anchoredPosition = CalcTargetAnchoredPosition(Mathf.Clamp(row, 0, this.totalRows - 1),
                                                                            Mathf.Clamp(col, 0, this.totalCols - 1));
            RefreshActiveFromContent();
        }

        private IEnumerator ScrollToCellRoutine(int row, int col, float duration)
        {
            if (this.dataList.Count == 0)
                yield break;

            Vector2 start = this.contentValue.anchoredPosition;
            Vector2 target = CalcTargetAnchoredPosition(Mathf.Clamp(row, 0, this.totalRows - 1),
                                                        Mathf.Clamp(col, 0, this.totalCols - 1));

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                this.contentValue.anchoredPosition = Vector2.Lerp(start, target, Mathf.Clamp01(elapsed / duration));
                RefreshActiveFromContent();
                yield return null;
            }

            this.contentValue.anchoredPosition = target;
            RefreshActiveFromContent();
        }

        /// <summary>
        /// Content position that reveals the cell, moving the shortest distance on each axis.
        /// </summary>
        private Vector2 CalcTargetAnchoredPosition(int row, int col)
        {
            Vector2 vpSize = this.viewportSize;
            Vector2 cSize = this.contentSize2D;

            // Offsets and extents below are all positive distances from the origin edge,
            // matching the layout ComputeItemAnchoredPosition produces.
            float currentOffsetX = this.ScrollOffsetX;
            float currentOffsetY = this.ScrollOffsetY;

            float itemNearX = col * this.colStride;
            float itemFarX = itemNearX + this.itemSize.x;
            float itemNearY = row * this.rowStride;
            float itemFarY = itemNearY + this.itemSize.y;

            // Move only far enough to uncover the clipped edge, leave the axis alone otherwise
            float targetOffsetX = currentOffsetX;
            if (itemNearX < currentOffsetX)
            {
                targetOffsetX = itemNearX;
            }
            else if (itemFarX > currentOffsetX + vpSize.x)
            {
                targetOffsetX = itemFarX - vpSize.x;
            }

            float targetOffsetY = currentOffsetY;
            if (itemNearY < currentOffsetY)
            {
                targetOffsetY = itemNearY;
            }
            else if (itemFarY > currentOffsetY + vpSize.y)
            {
                targetOffsetY = itemFarY - vpSize.y;
            }

            targetOffsetX = Mathf.Clamp(targetOffsetX, 0f, Mathf.Max(0f, cSize.x - vpSize.x));
            targetOffsetY = Mathf.Clamp(targetOffsetY, 0f, Mathf.Max(0f, cSize.y - vpSize.y));

            return ScrollOffsetToAnchoredPosition(targetOffsetX, targetOffsetY);
        }
    }
}
