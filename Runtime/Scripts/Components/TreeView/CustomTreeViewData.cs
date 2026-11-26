/*
 * CustomUI
 * ©Tomas Gut, 2025, All rights reserved.
 */

using System.Collections.Generic;
using System;

using UnityEngine;
#if UNITY_LOCALIZATION
using UnityEngine.Localization;
#endif

using CustomUI.Data;

namespace CustomUI.Components
{
    /// <summary>
    /// One node in a tree view hierarchy
    /// </summary>
    public class TreeViewData : IdentifiableData
    {
        public TreeViewData parent { get; private set; }
        public List<TreeViewData> children { get; private set; }
        public int depth { get; private set; }
        public bool isExpanded { get; set; }
        public bool hasChildren => this.children != null && this.children.Count > 0;

        public TreeViewData(uint inId,
#if UNITY_LOCALIZATION
                            LocalizedString inName,
#else
                            string inName,
#endif
                            TreeViewData inParent = null)
            : base(inId, inName)
        {
            this.parent = inParent;
            this.children = new List<TreeViewData>();
            this.depth = inParent != null ? inParent.depth + 1 : 0;
            this.isExpanded = false;
        }

        /// <summary>
        /// Appends a child, reparenting it and refreshing its subtree depth
        /// </summary>
        public void AddChild(TreeViewData child)
        {
            if (child == null)
                return;

            this.children.Add(child);
            child.parent = this;
            child.UpdateDepth();
        }

        /// <summary>
        /// Detaches a child. Its depth is left stale until it is reparented
        /// </summary>
        public void RemoveChild(TreeViewData child)
        {
            if (child == null)
                return;

            this.children.Remove(child);
            child.parent = null;
        }

        /// <summary>
        /// Recomputes depth for this node and every descendant
        /// </summary>
        private void UpdateDepth()
        {
            this.depth = parent != null ? parent.depth + 1 : 0;
            
            foreach (TreeViewData child in this.children)
            {
                child.UpdateDepth();
            }
        }

        /// <summary>
        /// Collapses this node and everything under it
        /// </summary>
        public void CollapseRecursive()
        {
            this.isExpanded = false;
            foreach (TreeViewData child in this.children)
            {
                child.CollapseRecursive();
            }
        }

        /// <summary>
        /// Expands this node and everything under it
        /// </summary>
        public void ExpandRecursive()
        {
            this.isExpanded = true;
            foreach (TreeViewData child in this.children)
            {
                child.ExpandRecursive();
            }
        }
    }

    /// <summary>
    /// Base for expandable tree view rows. Inherit from this rather than implementing IItem directly,
    /// it wires the expansion callback the TreeView listens on.
    /// </summary>
    public abstract class TreeViewItemBase : CustomButton, IItem
    {
        /// <summary>
        /// Raised to ask the TreeView to expand or collapse this row. Subscribed on bind
        /// </summary>
        public event Action onExpansionToggled;

        protected int index;
        protected TreeViewData data;

        protected override void Awake()
        {
            base.Awake();
            
            base.onClick += TriggerExpansionToggle;
        }

        /// <summary>
        /// Call from your item to request expansion/collapse. CustomTreeView owns the isExpanded flip and reflow
        /// </summary>
        protected virtual void TriggerExpansionToggle()
        {
            if (this.data == null || !this.data.hasChildren)
                return;

            this.onExpansionToggled?.Invoke();
        }

        /// <summary>
        /// Drops all expansion subscribers. Called on release so pooled rows do not
        /// accumulate stale lambdas across rebinds.
        /// </summary>
        public void ClearExpansionSubscribers()
        {
            this.onExpansionToggled = null;
        }

        /// <summary>
        /// Applies the expansion visuals, such as rotating an arrow icon
        /// </summary>
        public abstract void SetExpansionState(bool isExpanded, bool hasChildren);

        /// <summary>
        /// Applies indentation for the row's hierarchy depth
        /// </summary>
        public abstract void SetIndentation(int depth);

        /// <summary>
        /// Binds new data to the row as it enters the display
        /// </summary>
        public virtual void OnItemSet(IdentifiableData newData, int dataIndex)
        {
            this.data = (TreeViewData)newData;
            this.index = dataIndex;
        }

        /// <summary>
        /// Called as the row leaves the display
        /// </summary>
        public abstract void OnItemRelease();

        /// <summary>
        /// RectTransform the TreeView positions this row by
        /// </summary>
        public abstract RectTransform GetItemTransform();

        public abstract void SetItemSelection(bool inIsSelected);

        /// <summary>
        /// Id of the data currently bound to this row
        /// </summary>
        public abstract uint GetItemId();

        /// <summary>
        /// Index of the data currently bound to this row
        /// </summary>
        public abstract int GetItemIndex();
    }
}