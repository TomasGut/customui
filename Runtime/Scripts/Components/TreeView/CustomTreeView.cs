/*
 * CustomUI
 * ©Tomas Gut, 2025, All rights reserved.
 */

using System.Collections.Generic;
using System;

using UnityEngine;

using CustomUI.Data;

namespace CustomUI.Components
{
    /// <summary>
    /// Scroll view over a TreeViewData hierarchy. Flattens the expanded nodes into the list the
    /// base class scrolls, so every expand or collapse re-flattens and re-binds.
    /// </summary>
    [AddComponentMenu("Custom UI/Custom Tree View")]
    public class CustomTreeView : CustomScrollView
    {
        public Action<TreeViewData, bool> onNodeExpansionChanged;

        private List<TreeViewData> rootNodes;
        private List<IdentifiableData> flattenedVisible;

        protected override void Awake()
        {
            base.Awake();

            this.rootNodes = new List<TreeViewData>();
            this.flattenedVisible = new List<IdentifiableData>();
        }

        public override void SetData(List<IdentifiableData> newData)
        {
            if (newData == null || newData.Count == 0)
            {
                this.rootNodes.Clear();
                this.flattenedVisible.Clear();
                Clear();
                return;
            }

            this.rootNodes.Clear();
            int rootCount = newData.Count;
            for (int i = 0; i < rootCount; i++)
            {
                TreeViewData node = newData[i] as TreeViewData;

                if (node == null)
                    continue;

                this.rootNodes.Add(node);
            }

            RebuildFlattenedVisible();
            base.SetData(this.flattenedVisible);
            PopulateDictionaryWithAllNodes();
        }

        /// <summary>
        /// Flips a node open or shut and re-flattens. Leaf nodes are ignored.
        /// </summary>
        public void ToggleNodeExpansion(TreeViewData treeData)
        {
            if (treeData == null || !treeData.hasChildren)
                return;

            treeData.isExpanded = !treeData.isExpanded;
            this.onNodeExpansionChanged?.Invoke(treeData, treeData.isExpanded);

            RebuildPreservingState();
        }

        /// <summary>
        /// Expands the node's ancestors until it is visible, then scrolls to it.
        /// The node's own expansion state is left alone.
        /// </summary>
        public void ExpandToNode(TreeViewData node)
        {
            if (node == null)
                return;

            bool needsRebuild = false;

            TreeViewData current = node.parent;
            while (current != null)
            {
                if (!current.isExpanded)
                {
                    current.isExpanded = true;
                    this.onNodeExpansionChanged?.Invoke(current, true);
                    needsRebuild = true;
                }
                current = current.parent;
            }

            if (needsRebuild)
            {
                RebuildPreservingState();
            }

            int nodeIndex = this.flattenedVisible.IndexOf(node);
            if (nodeIndex >= 0)
            {
                ScrollToIndex(nodeIndex, true, 0.2f);
            }
        }

        /// <summary>
        /// Collapses every node in the tree.
        /// </summary>
        public void CollapseAll()
        {
            int count = this.rootNodes.Count;
            for (int i = 0; i < count; i++)
            {
                this.rootNodes[i].CollapseRecursive();
            }

            RebuildPreservingState();
        }

        /// <summary>
        /// Expands every node in the tree.
        /// </summary>
        public void ExpandAll()
        {
            int count = this.rootNodes.Count;
            for (int i = 0; i < count; i++)
            {
                this.rootNodes[i].ExpandRecursive();
            }

            RebuildPreservingState();
        }

        /// <summary>
        /// Expands every node shallower than maxDepth and collapses the rest.
        /// </summary>
        public void ExpandToDepth(int maxDepth)
        {
            ExpandToDepthRecursive(this.rootNodes, maxDepth);

            RebuildPreservingState();
        }

        /// <summary>
        /// Depth-first search for a node by id, collapsed branches included.
        /// </summary>
        public TreeViewData FindNodeById(uint id)
        {
            return FindNodeByIdRecursive(this.rootNodes, id);
        }

        /// <summary>
        /// Copy of the root list. The nodes themselves are shared, not cloned.
        /// </summary>
        public List<TreeViewData> GetRootNodes()
        {
            return new List<TreeViewData>(this.rootNodes);
        }

        /// <summary>
        /// Copy of the flattened nodes, in the order they are laid out.
        /// </summary>
        public List<TreeViewData> GetVisibleNodes()
        {
            int count = this.flattenedVisible.Count;
            List<TreeViewData> result = new List<TreeViewData>(count);
            for (int i = 0; i < count; i++)
            {
                result.Add((TreeViewData)this.flattenedVisible[i]);
            }
            return result;
        }

        /// <summary>
        /// Scrolls to a node. With expandToShow false a node inside a collapsed branch is a no-op.
        /// </summary>
        public void ScrollToNode(TreeViewData node, bool expandToShow = true)
        {
            if (node == null)
                return;

            if (expandToShow)
            {
                ExpandToNode(node);
                return;
            }

            int nodeIndex = this.flattenedVisible.IndexOf(node);
            if (nodeIndex >= 0)
            {
                ScrollToIndex(nodeIndex, true, 0.2f);
            }
        }

        /// <summary>
        /// Adds a child node. Only re-flattens when the parent is open, since a shut
        /// parent's children are not in the visible list anyway.
        /// </summary>
        public void AddNode(TreeViewData parentNode, TreeViewData newNode)
        {
            if (parentNode == null || newNode == null)
                return;

            parentNode.AddChild(newNode);

            if (!parentNode.isExpanded)
                return;

            RebuildPreservingState();
        }

        /// <summary>
        /// Detaches a node, and its whole subtree with it, then re-flattens.
        /// </summary>
        public void RemoveNode(TreeViewData node)
        {
            if (node == null)
                return;

            TreeViewData parent = node.parent;
            if (parent != null)
            {
                parent.RemoveChild(node);
            }
            else
            {
                this.rootNodes.Remove(node);
            }

            RebuildPreservingState();
        }

        public TreeViewData GetParentNode(TreeViewData node)
        {
            return node?.parent;
        }

        public List<TreeViewData> GetChildren(TreeViewData node)
        {
            if (node == null || !node.hasChildren)
                return new List<TreeViewData>();

            return new List<TreeViewData>(node.children);
        }

        /// <summary>
        /// True when every ancestor is open, so the node sits in the flattened list.
        /// </summary>
        public bool IsNodeVisible(TreeViewData node)
        {
            if (node == null)
                return false;

            return this.flattenedVisible.Contains(node);
        }

        protected override void OnItemBound(IItem item)
        {
            int dataIndex = item.GetItemIndex();
            if (dataIndex < 0 || dataIndex >= base.dataList.Count)
                return;

            TreeViewData treeData = (TreeViewData)base.dataList[dataIndex];

            TreeViewItemBase treeItemBase = item as TreeViewItemBase;
            if (object.ReferenceEquals(treeItemBase, null))
                return;

            treeItemBase.SetExpansionState(treeData.isExpanded, treeData.hasChildren);
            treeItemBase.SetIndentation(treeData.depth);

            // The lambda below captures treeData, so a pooled row would stack one per rebind
            treeItemBase.ClearExpansionSubscribers();
            treeItemBase.onExpansionToggled += () => ToggleNodeExpansion(treeData);
        }

        /// <summary>
        /// Re-flattens and re-binds, carrying the selection across. The base SetData wipes
        /// selectedIds, which would otherwise clear every selection on each expand or collapse.
        /// Scroll position is not preserved, base SetData resets startIndex to 0.
        /// </summary>
        private void RebuildPreservingState()
        {
            HashSet<uint> selectionSnapshot = new HashSet<uint>(this.selectedIds);

            RebuildFlattenedVisible();

            if (this.flattenedVisible.Count == 0)
            {
                Clear();
                return;
            }

            base.SetData(this.flattenedVisible);
            PopulateDictionaryWithAllNodes();

            // Restore the selection, dropping ids whose nodes have left the tree
            foreach (uint id in selectionSnapshot)
            {
                if (!this.dataDictionary.ContainsKey(id))
                    continue;

                this.selectedIds.Add(id);
            }

            // base.SetData bound the rows against an empty selection, so reapply the visuals
            int activeCount = GetActiveItemCount();
            for (int i = 0; i < activeCount; i++)
            {
                IItem activeItem = GetActiveItem(i);
                if (object.ReferenceEquals(activeItem, null))
                    continue;

                if (!this.selectedIds.Contains(activeItem.GetItemId()))
                    continue;

                activeItem.SetItemSelection(true);
            }
        }

        /// <summary>
        /// Registers the whole tree in the base dataDictionary, not just the flattened rows,
        /// so selection and its callbacks still resolve nodes inside collapsed branches.
        /// </summary>
        private void PopulateDictionaryWithAllNodes()
        {
            int count = this.rootNodes.Count;
            for (int i = 0; i < count; i++)
            {
                AddNodeAndDescendantsToDictionary(this.rootNodes[i]);
            }
        }

        private void AddNodeAndDescendantsToDictionary(TreeViewData node)
        {
            if (node == null)
                return;

            if (!this.dataDictionary.ContainsKey(node.id))
            {
                this.dataDictionary.Add(node.id, node);
            }

            if (!node.hasChildren)
                return;

            int childCount = node.children.Count;
            for (int i = 0; i < childCount; i++)
            {
                AddNodeAndDescendantsToDictionary(node.children[i]);
            }
        }

        private void RebuildFlattenedVisible()
        {
            this.flattenedVisible.Clear();

            int rootCount = this.rootNodes.Count;
            for (int i = 0; i < rootCount; i++)
            {
                AppendVisibleRecursive(this.rootNodes[i]);
            }
        }

        private void AppendVisibleRecursive(TreeViewData node)
        {
            if (node == null)
                return;

            this.flattenedVisible.Add(node);

            if (!node.isExpanded || !node.hasChildren)
                return;

            int childCount = node.children.Count;
            for (int i = 0; i < childCount; i++)
            {
                AppendVisibleRecursive(node.children[i]);
            }
        }

        private void ExpandToDepthRecursive(List<TreeViewData> nodes, int maxDepth)
        {
            int count = nodes.Count;
            for (int i = 0; i < count; i++)
            {
                TreeViewData node = nodes[i];
                if (node.depth < maxDepth && node.hasChildren)
                {
                    node.isExpanded = true;
                    ExpandToDepthRecursive(node.children, maxDepth);
                }
                else
                {
                    node.isExpanded = false;
                }
            }
        }

        private TreeViewData FindNodeByIdRecursive(List<TreeViewData> nodes, uint id)
        {
            int count = nodes.Count;
            for (int i = 0; i < count; i++)
            {
                TreeViewData node = nodes[i];
                if (node.id == id)
                    return node;

                if (!node.hasChildren)
                    continue;

                TreeViewData found = FindNodeByIdRecursive(node.children, id);
                if (found != null)
                    return found;
            }
            return null;
        }
    }
}
