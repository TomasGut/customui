/*
 * CustomUI
 * ©Tomas Gut, 2025, All rights reserved.
 */

using System.Collections.Generic;

using CustomUI.Core;
using CustomUI.Data;

namespace CustomUI.Components
{
    public partial class CustomScrollView
    {
        protected HashSet<uint> selectedIds;

        private bool isUpdatingSelection;

        /// <summary>
        /// Selects or deselects an item by data id. Under <see cref="isSingleItemSelection"/>
        /// selecting one clears every other selection.
        /// </summary>
        /// <param name="invokeCallback">False still updates state and visuals, but fires no
        /// <see cref="onSelectionChanged"/> - neither for this item nor for ones cleared alongside it.</param>
        public void SetSelectedItem(uint id, bool isSelected, bool invokeCallback = true)
        {
            if (this.isUpdatingSelection)
                return;

            if (!this.dataDictionary.ContainsKey(id))
                return;

            bool isCurrentlySelected = this.selectedIds.Contains(id);
            if (isCurrentlySelected == isSelected)
                return;

            IItem activeItem = FindActiveItemById(id);

            // Only CustomButton carries isSelectable. Other interactables, and pooled items, are not gated.
            if (isSelected && !object.ReferenceEquals(activeItem, null))
            {
                CustomButton button = activeItem as CustomButton;
                if (!object.ReferenceEquals(button, null) && !button.isSelectable)
                    return;
            }

            // Reentrancy guard, and it is not exception safe: a throwing onSelectionChanged listener
            // leaves this stuck true, after which every selection call silently early-returns.
            this.isUpdatingSelection = true;

            if (isSelected && this.isSingleItemSelectionValue)
            {
                DeselectAllExcept(id, invokeCallback);
            }

            if (isSelected)
            {
                this.selectedIds.Add(id);
            }
            else
            {
                this.selectedIds.Remove(id);
            }

            if (!object.ReferenceEquals(activeItem, null))
            {
                activeItem.SetItemSelection(isSelected);
            }

            if (invokeCallback && this.dataDictionary.TryGetValue(id, out IdentifiableData data))
            {
                this.onSelectionChanged?.Invoke(data, isSelected);
            }

            this.isUpdatingSelection = false;
        }

        /// <summary>
        /// Same, addressed by index in the data list. Routes through the id overload, so every
        /// selection rule still applies.
        /// </summary>
        public void SetSelectedItem(int index, bool isSelected, bool invokeCallback = true)
        {
            if (index < 0 || index >= this.dataList.Count)
                return;

            SetSelectedItem(this.dataList[index].id, isSelected, invokeCallback);
        }

        public bool IsSelected(uint id) => this.selectedIds.Contains(id);
        
        /// <summary>
        /// Snapshot of the selected ids. At most one in single-selection mode.
        /// </summary>
        public uint[] GetSelectedIds()
        {
            uint[] result = new uint[this.selectedIds.Count];
            this.selectedIds.CopyTo(result);
            return result;
        }

        /// <summary>
        /// Snapshot of the selected data. At most one in single-selection mode.
        /// </summary>
        public IdentifiableData[] GetSelectedItems()
        {
            IdentifiableData[] result = new IdentifiableData[this.selectedIds.Count];
            int writeIndex = 0;
            foreach (uint id in this.selectedIds)
            {
                if (!this.dataDictionary.TryGetValue(id, out IdentifiableData data))
                    continue;

                result[writeIndex++] = data;
            }

            if (writeIndex == result.Length)
                return result;

            // Some selected ids had no data left in the dictionary, so shrink the result
            IdentifiableData[] trimmed = new IdentifiableData[writeIndex];
            for (int i = 0; i < writeIndex; i++)
            {
                trimmed[i] = result[i];
            }
            return trimmed;
        }

        private void OnItemSelectedChanged(bool selected, CustomInteractable interactable)
        {
            if (this.isUpdatingSelection)
                return;

            IItem item = interactable as IItem;
            if (object.ReferenceEquals(item, null))
                return;

            SetSelectedItem(item.GetItemId(), selected);
        }

        private void DeselectAllExcept(uint exceptId, bool invokeCallback)
        {
            if (this.selectedIds.Count == 0)
                return;

            uint[] currentSelected = new uint[this.selectedIds.Count];
            this.selectedIds.CopyTo(currentSelected);

            for (int i = 0; i < currentSelected.Length; i++)
            {
                uint otherId = currentSelected[i];
                if (otherId == exceptId)
                    continue;

                this.selectedIds.Remove(otherId);

                IItem activeOther = FindActiveItemById(otherId);
                if (!object.ReferenceEquals(activeOther, null))
                {
                    activeOther.SetItemSelection(false);
                }

                if (invokeCallback && this.dataDictionary.TryGetValue(otherId, out IdentifiableData otherData))
                {
                    this.onSelectionChanged?.Invoke(otherData, false);
                }
            }
        }
    }
}
