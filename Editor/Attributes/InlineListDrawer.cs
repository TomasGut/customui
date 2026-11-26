/*
 * Custom UI
 * ©Tomas Gut, 2025, All rights reserved.
 */

using System.Collections.Generic;

using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

using CustomUI.Attributes;

namespace CustomUI.Editor.Core
{
    [CustomPropertyDrawer(typeof(InlineListAttribute))]
    public class InlineListDrawer : PropertyDrawer
    {
        private const string ADD_ICON_NAME = "Toolbar Plus";
        private const string REMOVE_ICON_NAME = "Toolbar Minus";
        private const string ADD_TOOLTIP = "Add element";
        private const string REMOVE_TOOLTIP = "Remove element";
        private const string MISUSE_MESSAGE = "[InlineList] works only on arrays and lists";
        private const string KEY_SEPARATOR = "|";
        private const float SPACING = 2f;
        private const float BUTTON_WIDTH = 30f;
        private const float ADD_BUTTON_PADDING_RIGHT = 6f;  
        private const float SIZE_FIELD_WIDTH = 48f;
        private const float FOLDOUT_OFFSET = 12f;
        private const int NO_PENDING_REMOVAL = -1;

        private static readonly Color contentBackgroundColor = new Color(0f, 0f, 0f, 0.1f);

        private class ListState
        {
            public SerializedObject serializedObject;
            public ReorderableList list;
            public int pendingRemoveIndex = NO_PENDING_REMOVAL;
        }

        // Drawers are shared, so state is cached per target + property path
        private static readonly Dictionary<string, ListState> states = new Dictionary<string, ListState>();

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            // Strings are char arrays; PropertyField here would recurse
            if (!this.IsCollection(property))
            {
                EditorGUI.LabelField(position, label.text, MISUSE_MESSAGE);
                return;
            }

            label = EditorGUI.BeginProperty(position, label, property);

            Rect headerRect = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
            this.DrawHeader(headerRect, property, label);

            if (property.isExpanded)
            {
                ListState state = this.GetState(property);

                Rect listRect = EditorGUI.IndentedRect(new Rect(position.x, headerRect.yMax + SPACING, position.width, state.list.GetHeight()));

                // Before DoList so the selection highlight stays on top
                if (Event.current.type == EventType.Repaint)
                {
                    EditorGUI.DrawRect(listRect, contentBackgroundColor);
                }

                // listRect is already indented
                int previousIndent = EditorGUI.indentLevel;
                EditorGUI.indentLevel = 0;
                state.list.DoList(listRect);
                EditorGUI.indentLevel = previousIndent;

                Rect addRect = new Rect(listRect.xMax - BUTTON_WIDTH - ADD_BUTTON_PADDING_RIGHT, listRect.yMax + SPACING, BUTTON_WIDTH, EditorGUIUtility.singleLineHeight);

                // Copies the last element, like Unity's default
                if (GUI.Button(addRect, EditorGUIUtility.TrIconContent(ADD_ICON_NAME, ADD_TOOLTIP), EditorStyles.miniButton))
                {
                    property.arraySize++;
                }

                this.ApplyPendingRemoval(state, property);
            }

            EditorGUI.EndProperty();
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            float height = EditorGUIUtility.singleLineHeight;

            if (!this.IsCollection(property) || !property.isExpanded)
                return height;

            ListState state = this.GetState(property);

            height += SPACING + state.list.GetHeight() + SPACING + EditorGUIUtility.singleLineHeight;
            return height;
        }

        private bool IsCollection(SerializedProperty property)
        {
            return property.isArray && property.propertyType != SerializedPropertyType.String;
        }

        private void DrawHeader(Rect rect, SerializedProperty property, GUIContent label)
        {
            Rect foldoutRect = new Rect(rect.x, rect.y, rect.width - SIZE_FIELD_WIDTH - SPACING, rect.height);
            Rect sizeRect = new Rect(rect.xMax - SIZE_FIELD_WIDTH, rect.y, SIZE_FIELD_WIDTH, rect.height);

            property.isExpanded = EditorGUI.Foldout(foldoutRect, property.isExpanded, label, true);

            // Indent would push the value out of the narrow rect
            int previousIndent = EditorGUI.indentLevel;
            EditorGUI.indentLevel = 0;

            // Delayed: resizes once on confirm, not per keystroke
            int newSize = EditorGUI.DelayedIntField(sizeRect, property.arraySize);

            EditorGUI.indentLevel = previousIndent;

            if (newSize != property.arraySize)
            {
                property.arraySize = Mathf.Max(0, newSize);
            }
        }

        private ListState GetState(SerializedProperty property)
        {
            string key = property.serializedObject.targetObject.GetInstanceID().ToString()
                         + KEY_SEPARATOR + property.propertyPath;

            ListState state;

            // Inspector rebuild creates a new SerializedObject, rebind to it
            if (states.TryGetValue(key, out state) && state.serializedObject == property.serializedObject)
            {
                state.list.serializedProperty = property;
                return state;
            }

            state = new ListState();
            state.serializedObject = property.serializedObject;
            state.list = this.CreateList(property, state);
            states[key] = state;

            return state;
        }

        private ReorderableList CreateList(SerializedProperty property, ListState state)
        {
            InlineListAttribute attr = (InlineListAttribute)this.attribute;

            // Own add/remove buttons; no header, footer or background = no box
            ReorderableList list = new ReorderableList(property.serializedObject, property, true, false, false, false);
            list.headerHeight = 0f;
            list.footerHeight = 0f;
            list.showDefaultBackground = false;
            list.drawFooterCallback = (Rect rect) => { };

            // serializedProperty is refreshed each frame in GetState
            list.elementHeightCallback = (int index) => this.GetElementHeight(list.serializedProperty, index);
            list.drawElementCallback = (Rect rect, int index, bool isActive, bool isFocused) =>
                                        this.DrawElement(rect, list.serializedProperty, index, state, attr);

            return list;
        }

        private float GetElementHeight(SerializedProperty property, int index)
        {
            // Row may already be gone after this frame's removal
            if (index >= property.arraySize)
                return EditorGUIUtility.singleLineHeight;

            SerializedProperty element = property.GetArrayElementAtIndex(index);
            return EditorGUI.GetPropertyHeight(element, true) + SPACING;
        }

        private void DrawElement(Rect rect, SerializedProperty property, int index, ListState state, InlineListAttribute attr)
        {
            if (index >= property.arraySize)
                return;

            SerializedProperty element = property.GetArrayElementAtIndex(index);

            float y = rect.y + SPACING * 0.5f;
            Rect removeRect = new Rect(rect.xMax - BUTTON_WIDTH, y, BUTTON_WIDTH, EditorGUIUtility.singleLineHeight);
            Rect fieldRect = new Rect(rect.x, y, rect.width - BUTTON_WIDTH - SPACING, rect.height - SPACING);

            // Keeps foldout arrows clear of the drag handle
            if (element.propertyType == SerializedPropertyType.Generic || element.propertyType == SerializedPropertyType.ManagedReference)
            {
                fieldRect.x += FOLDOUT_OFFSET;
                fieldRect.width -= FOLDOUT_OFFSET;
            }

            GUIContent elementLabel = new GUIContent(element.displayName);
            if (attr != null && attr.nameableElements)
            {
                elementLabel.text = NameableLabelResolver.ResolveLabel(element, attr.nameProperty, elementLabel);
            }

            EditorGUI.PropertyField(fieldRect, element, elementLabel, true);

            // Deferred: removing now would shift rows mid-iteration
            if (GUI.Button(removeRect, EditorGUIUtility.TrIconContent(REMOVE_ICON_NAME, REMOVE_TOOLTIP), EditorStyles.miniButton))
            {
                state.pendingRemoveIndex = index;
            }
        }

        private void ApplyPendingRemoval(ListState state, SerializedProperty property)
        {
            if (state.pendingRemoveIndex == NO_PENDING_REMOVAL)
                return;

            int index = state.pendingRemoveIndex;
            state.pendingRemoveIndex = NO_PENDING_REMOVAL;

            if (index >= property.arraySize)
                return;

            int sizeBefore = property.arraySize;
            property.DeleteArrayElementAtIndex(index);

            // Assigned object references need a second delete
            if (property.arraySize == sizeBefore)
            {
                property.DeleteArrayElementAtIndex(index);
            }

            // Stop selection/focus jumping to the next row
            state.list.ClearSelection();
            GUIUtility.keyboardControl = 0;
        }
    }
}
