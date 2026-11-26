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
        protected const float SPACING = 2f;
        protected const float BUTTON_WIDTH = 30f;
        private const float ADD_BUTTON_PADDING_RIGHT = 6f;
        private const float SIZE_FIELD_WIDTH = 48f;
        protected const float FOLDOUT_OFFSET = 12f;
        private const int NO_PENDING_REMOVAL = -1;

        private static readonly Color contentBackgroundColor = new Color(0f, 0f, 0f, 0.1f);

        protected class ListState
        {
            public SerializedObject serializedObject;
            public ReorderableList list;
            public int pendingRemoveIndex = NO_PENDING_REMOVAL;

            // Row -> array index map for drawers that display in another order; null means array order
            public int[] displayOrder;
        }

        // Drawers are shared, so state is cached per target + property path
        private static readonly Dictionary<string, ListState> states = new Dictionary<string, ListState>();

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            // Strings are char arrays; PropertyField here would recurse
            if (!this.IsCollection(property))
            {
                EditorGUI.LabelField(position, label.text, this.GetMisuseMessage());
                return;
            }

            // Field owns foldout state, array owns the elements (same property for lists)
            SerializedProperty arrayProperty = this.GetArrayProperty(property);

            label = EditorGUI.BeginProperty(position, label, property);

            Rect headerRect = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
            this.DrawHeader(headerRect, property, arrayProperty, label);

            if (property.isExpanded)
            {
                ListState state = this.GetState(property, arrayProperty);

                Rect listRect = EditorGUI.IndentedRect(new Rect(position.x, headerRect.yMax + SPACING, position.width, state.list.GetHeight()));

                // Before DoList so the selection highlight stays on top
                if (Event.current.type == EventType.Repaint)
                {
                    EditorGUI.DrawRect(listRect, contentBackgroundColor);
                }

                this.OnBeforeDrawList(property, state);

                // listRect is already indented
                int previousIndent = EditorGUI.indentLevel;
                EditorGUI.indentLevel = 0;
                state.list.DoList(listRect);
                EditorGUI.indentLevel = previousIndent;

                Rect addRect = new Rect(listRect.xMax - BUTTON_WIDTH - ADD_BUTTON_PADDING_RIGHT, listRect.yMax + SPACING, BUTTON_WIDTH, EditorGUIUtility.singleLineHeight);

                // Copies the last element, like Unity's default
                if (GUI.Button(addRect, EditorGUIUtility.TrIconContent(ADD_ICON_NAME, ADD_TOOLTIP), EditorStyles.miniButton))
                {
                    arrayProperty.arraySize++;
                }

                this.ApplyPendingRemoval(state, arrayProperty);
            }

            EditorGUI.EndProperty();
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            float height = EditorGUIUtility.singleLineHeight;

            if (!this.IsCollection(property) || !property.isExpanded)
                return height;

            ListState state = this.GetState(property, this.GetArrayProperty(property));

            height += SPACING + state.list.GetHeight() + SPACING + EditorGUIUtility.singleLineHeight;
            return height;
        }

        protected virtual bool IsCollection(SerializedProperty property)
        {
            return property.isArray && property.propertyType != SerializedPropertyType.String;
        }

        protected virtual string GetMisuseMessage()
        {
            return MISUSE_MESSAGE;
        }

        // Property holding the elements; a list is its own array
        protected virtual SerializedProperty GetArrayProperty(SerializedProperty property)
        {
            return property;
        }

        protected virtual bool IsDraggable()
        {
            return true;
        }

        // Called right before the list is drawn, lets subclasses refresh per-frame data
        protected virtual void OnBeforeDrawList(SerializedProperty property, ListState state)
        {
        }

        private void DrawHeader(Rect rect, SerializedProperty property, SerializedProperty arrayProperty, GUIContent label)
        {
            Rect foldoutRect = new Rect(rect.x, rect.y, rect.width - SIZE_FIELD_WIDTH - SPACING, rect.height);
            Rect sizeRect = new Rect(rect.xMax - SIZE_FIELD_WIDTH, rect.y, SIZE_FIELD_WIDTH, rect.height);

            property.isExpanded = EditorGUI.Foldout(foldoutRect, property.isExpanded, label, true);

            // Indent would push the value out of the narrow rect
            int previousIndent = EditorGUI.indentLevel;
            EditorGUI.indentLevel = 0;

            // Delayed: resizes once on confirm, not per keystroke
            int newSize = EditorGUI.DelayedIntField(sizeRect, arrayProperty.arraySize);

            EditorGUI.indentLevel = previousIndent;

            if (newSize != arrayProperty.arraySize)
            {
                arrayProperty.arraySize = Mathf.Max(0, newSize);
            }
        }

        private ListState GetState(SerializedProperty property, SerializedProperty arrayProperty)
        {
            string key = property.serializedObject.targetObject.GetEntityId().ToString()
                         + KEY_SEPARATOR + property.propertyPath;

            ListState state;

            // Inspector rebuild creates a new SerializedObject, rebind to it
            if (states.TryGetValue(key, out state) && state.serializedObject == property.serializedObject)
            {
                state.list.serializedProperty = arrayProperty;
                return state;
            }

            state = new ListState();
            state.serializedObject = property.serializedObject;
            state.list = this.CreateList(arrayProperty, state);
            states[key] = state;

            return state;
        }

        private ReorderableList CreateList(SerializedProperty arrayProperty, ListState state)
        {
            // Own add/remove buttons; no header, footer or background = no box
            ReorderableList list = new ReorderableList(arrayProperty.serializedObject, arrayProperty, this.IsDraggable(), false, false, false);
            list.headerHeight = 0f;
            list.footerHeight = 0f;
            list.showDefaultBackground = false;
            list.drawFooterCallback = (Rect rect) => { };

            // serializedProperty is refreshed each frame in GetState
            list.elementHeightCallback = (int index) => this.GetElementHeight(list.serializedProperty, index, state);
            list.drawElementCallback = (Rect rect, int index, bool isActive, bool isFocused) =>
                                        this.DrawElement(rect, list.serializedProperty, index, state);

            return list;
        }

        protected virtual float GetElementHeight(SerializedProperty arrayProperty, int index, ListState state)
        {
            // Row may already be gone after this frame's removal
            if (index >= arrayProperty.arraySize)
                return EditorGUIUtility.singleLineHeight;

            SerializedProperty element = arrayProperty.GetArrayElementAtIndex(index);
            return EditorGUI.GetPropertyHeight(element, true) + SPACING;
        }

        protected virtual void DrawElement(Rect rect, SerializedProperty arrayProperty, int index, ListState state)
        {
            if (index >= arrayProperty.arraySize)
                return;

            SerializedProperty element = arrayProperty.GetArrayElementAtIndex(index);

            Rect fieldRect;
            Rect removeRect;
            this.GetRowRects(rect, out fieldRect, out removeRect);

            fieldRect = this.ApplyFoldoutOffset(fieldRect, element);

            InlineListAttribute attr = this.attribute as InlineListAttribute;

            GUIContent elementLabel = new GUIContent(element.displayName);
            if (attr != null && attr.nameableElements)
            {
                elementLabel.text = NameableLabelResolver.ResolveLabel(element, attr.nameProperty, elementLabel);
            }

            EditorGUI.PropertyField(fieldRect, element, elementLabel, true);

            this.DrawRemoveButton(removeRect, index, state);
        }

        // Splits a row into the field area and the remove button on the right
        protected void GetRowRects(Rect rect, out Rect fieldRect, out Rect removeRect)
        {
            float y = rect.y + SPACING * 0.5f;
            removeRect = new Rect(rect.xMax - BUTTON_WIDTH, y, BUTTON_WIDTH, EditorGUIUtility.singleLineHeight);
            fieldRect = new Rect(rect.x, y, rect.width - BUTTON_WIDTH - SPACING, rect.height - SPACING);
        }

        protected Rect ApplyFoldoutOffset(Rect rect, SerializedProperty property)
        {
            // Keeps foldout arrows clear of the drag handle
            if (property.propertyType == SerializedPropertyType.Generic || property.propertyType == SerializedPropertyType.ManagedReference)
            {
                rect.x += FOLDOUT_OFFSET;
                rect.width -= FOLDOUT_OFFSET;
            }

            return rect;
        }

        protected void DrawRemoveButton(Rect removeRect, int index, ListState state)
        {
            // Deferred: removing now would shift rows mid-iteration
            if (GUI.Button(removeRect, EditorGUIUtility.TrIconContent(REMOVE_ICON_NAME, REMOVE_TOOLTIP), EditorStyles.miniButton))
            {
                state.pendingRemoveIndex = index;
            }
        }

        private void ApplyPendingRemoval(ListState state, SerializedProperty arrayProperty)
        {
            if (state.pendingRemoveIndex == NO_PENDING_REMOVAL)
                return;

            int index = state.pendingRemoveIndex;
            state.pendingRemoveIndex = NO_PENDING_REMOVAL;

            if (index >= arrayProperty.arraySize)
                return;

            int sizeBefore = arrayProperty.arraySize;
            arrayProperty.DeleteArrayElementAtIndex(index);

            // Assigned object references need a second delete
            if (arrayProperty.arraySize == sizeBefore)
            {
                arrayProperty.DeleteArrayElementAtIndex(index);
            }

            // Stop selection/focus jumping to the next row
            state.list.ClearSelection();
            GUIUtility.keyboardControl = 0;
        }
    }
}
