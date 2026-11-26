using CustomUI.Data;
using UnityEngine;

namespace CustomUI.Components
{
    public interface IItem
    {
        /// <summary>
        /// Binds new data to the item as it enters the display
        /// </summary>
        /// <param name="newData">Data to display</param>
        /// <param name="dataIndex">Index of that data in the source list</param>
        public void OnItemSet(IdentifiableData newData, int dataIndex);

        /// <summary>
        /// Called as the item leaves the display
        /// </summary>
        public void OnItemRelease();

        public RectTransform GetItemTransform();

        public void SetItemSelection(bool inIsSelected);

        public uint GetItemId();
        
        public int GetItemIndex();
    }
}
