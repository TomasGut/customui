using CustomUI.Components;
using UnityEditor;
using UnityEngine;

namespace CustomUIEditor.Components
{
    [CustomEditor(typeof(CustomTreeView))]
    [CanEditMultipleObjects]
    public class CustomTreeViewEditor : CustomScrollViewEditor
    {
    }
}
