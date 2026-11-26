/*
 * CustomUI
 * ©Tomas Gut, 2025, All rights reserved.
 */

using System.Collections;

using UnityEngine;

using CustomUI.Core;

namespace CustomUI.Components
{
    public partial class CustomScrollView
    {
        private Coroutine scrollRoutine;

        /// <summary>
        /// Relinks one active item to its neighbors, so navigation follows the pooled order.
        /// </summary>
        private void UpdateNavigationReferencesAt(int activeIndex)
        {
            if (activeIndex < 0 || activeIndex >= this.activeItems.Count)
                return;

            CustomInteractable current = this.activeItems[activeIndex] as CustomInteractable;
            if (object.ReferenceEquals(current, null))
                return;

            Vector2 forwardDir  = this.isVertical ? Vector2.down : Vector2.right;
            Vector2 backwardDir = this.isVertical ? Vector2.up : Vector2.left;

            int lastIndex = this.activeItems.Count - 1;

            CustomInteractable prev = activeIndex > 0 ? this.activeItems[activeIndex - 1] as CustomInteractable : null;
            CustomInteractable next = activeIndex < lastIndex ? this.activeItems[activeIndex + 1] as CustomInteractable : null;

            current.SetPredefinedInteractable(backwardDir, prev);
            current.SetPredefinedInteractable(forwardDir,  next);
        }

        private void InteractableFocused(bool isFocused, CustomInteractable focusedItem)
        {
            if (!isFocused)
                return;

            IItem item = focusedItem as IItem;

            if (object.ReferenceEquals(item, null))
                return;

            int dataIndex = item.GetItemIndex();
            int activeIndex = GetActiveIndexFromDataIndex(dataIndex);

            if (activeIndex > 0 && activeIndex < this.activeItems.Count - 1)
                return;

            ScrollToIndex(dataIndex, activeIndex < 2, 0.1f);
        }

        private void ItemCancelled()
        {
            this.onItemCancelled?.Invoke();
        }

        private int GetActiveIndexFromDataIndex(int dataIndex)
        {
            int localIndex = dataIndex - this.startIndex;

            if (localIndex < 0 || localIndex >= this.activeItems.Count)
                return -1; // not visible

            return localIndex;
        }

        /// <summary>
        /// Jumps the content so the given index is visible, then refreshes the pool.
        /// </summary>
        /// <param name="scrollToStart">True aligns the item with the viewport start, false with its end.</param>
        protected void ScrollToIndex(int index, bool scrollToStart)
        {
            if (!TryComputeDesiredOffset(index, scrollToStart, out float desiredOffset))
                return;

            Vector2 anchored = this.contentValue.anchoredPosition;
            if (this.axisTypeValue == AxisType.Vertical)
            {
                anchored.y = desiredOffset;
            }
            else
            {
                anchored.x = -desiredOffset;
            }

            this.contentValue.anchoredPosition = anchored;

            RefreshActiveFromContent();
        }

        /// <summary>
        /// Same, but animated over duration. Cancels any scroll already running.
        /// </summary>
        protected void ScrollToIndex(int index, bool scrollToStart, float duration)
        {
            if (this.scrollRoutine != null)
                StopCoroutine(this.scrollRoutine);

            this.scrollRoutine = StartCoroutine(ScrollToIndexRoutine(index, scrollToStart, duration));
        }

        private IEnumerator ScrollToIndexRoutine(int index, bool scrollToStart, float duration)
        {
            if (!TryComputeDesiredOffset(index, scrollToStart, out float desiredOffset))
                yield break;

            Vector2 startAnchored = this.contentValue.anchoredPosition;
            Vector2 targetAnchored = startAnchored;

            if (this.axisTypeValue == AxisType.Vertical)
            {
                targetAnchored.y = desiredOffset;
            }
            else
            {
                targetAnchored.x = -desiredOffset;
            }

            // Unscaled time, so menus still scroll while the game is paused
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                this.contentValue.anchoredPosition = Vector2.Lerp(startAnchored, targetAnchored, t);
                RefreshActiveFromContent();
                yield return null;
            }

            this.contentValue.anchoredPosition = targetAnchored;
            RefreshActiveFromContent();
        }

        /// <summary>
        /// Clamped offset that aligns the item at <paramref name="index"/> with the viewport start or end.
        /// </summary>
        /// <returns>False when there is no data to scroll.</returns>
        private bool TryComputeDesiredOffset(int index, bool scrollToStart, out float desiredOffset)
        {
            desiredOffset = 0f;
            if (this.dataList == null || this.dataList.Count == 0)
                return false;

            index = Mathf.Clamp(index, 0, this.dataList.Count - 1);

            float cachedContentLength = this.contentLength;
            float cachedViewportLength = this.viewportLength;
            float maxOffset = Mathf.Max(0f, cachedContentLength - cachedViewportLength);
            float partSize = this.itemSize + this.itemsSpacing;

            desiredOffset = scrollToStart
                                ? index * partSize
                                : (index + 1) * partSize - cachedViewportLength;

            desiredOffset = Mathf.Clamp(desiredOffset, 0f, maxOffset);
            return true;
        }
    }
}
