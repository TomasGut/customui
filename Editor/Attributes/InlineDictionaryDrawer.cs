/*
 * Custom UI
 * ©Tomas Gut, 2025, All rights reserved.
 */

using System;
using System.Collections.Generic;
using System.Reflection;

using UnityEditor;
using UnityEngine;

using CustomUI.Attributes;

namespace CustomUI.Editor.Core
{
    /// <summary>
    /// Inline drawer for Unity's serialized Dictionary. The dictionary serializes as an array of key/value
    /// entries, so <see cref="InlineListDrawer"/> is reused, drawing each entry as key | value without a label.
    /// </summary>
    [CustomPropertyDrawer(typeof(InlineDictionaryAttribute))]
    public class InlineDictionaryDrawer : InlineListDrawer
    {
        // Entry child names, the same ones Unity's own DictionaryDrawer reads
        private const string KEY_PROPERTY_NAME = "key";
        private const string VALUE_PROPERTY_NAME = "value";
        private const string MISUSE_MESSAGE = "[InlineDictionary] works only on serialized dictionaries";
        private const string WARNING_ICON_NAME = "console.warnicon.sml";
        private const string DUPLICATE_KEY_TOOLTIP = "Duplicate key, entry is ignored at runtime";
        private const string NULL_KEY_TOOLTIP = "Null key, entry is ignored at runtime";
        private const float WARNING_ICON_WIDTH = 18f;
        private const int NOT_FOUND = -1;

        // Entries of any array, including the dictionary's own, sit under this path segment
        private const string ARRAY_DATA_SEGMENT = ".Array.data[";
        private const char PATH_SEPARATOR = '.';

        // Internal SerializedProperty method Unity's own dictionary view sorts its rows with
        private const string SORTED_INDICES_METHOD_NAME = "GetDictionarySortedIndices";
        private const bool SORT_ASCENDING = true;

        private static readonly int[] noIndices = new int[0];

        // Null when a Unity update renamed or changed it; rows then stay in array order
        private static readonly MethodInfo sortedIndicesMethod = FindSortedIndicesMethod();

        // Refreshed right before each DoList, which draws its rows synchronously
        private int[] duplicateIndices = noIndices;
        private int[] nullKeyIndices = noIndices;

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            // Unity applies the field's attribute to keys and values too (it only skips that for arrays and lists),
            // so those are handed back; a repeated PropertyField on the same property falls through to Unity's default
            if (this.IsInsideDictionary(property))
            {
                EditorGUI.PropertyField(position, property, label, true);
                return;
            }

            base.OnGUI(position, property, label);
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            // Same hand-back as in OnGUI
            if (this.IsInsideDictionary(property))
                return EditorGUI.GetPropertyHeight(property, label, true);

            return base.GetPropertyHeight(property, label);
        }

        protected override bool IsCollection(SerializedProperty property)
        {
            // Serialized dictionaries surface as Generic arrays of key/value entries, like a list
            if (property.propertyType != SerializedPropertyType.Generic || !property.isArray)
                return false;

            // Guards against a list used as the dictionary's value type
            return this.IsDictionaryField() && !this.IsInsideDictionary(property);
        }

        protected override string GetMisuseMessage()
        {
            return MISUSE_MESSAGE;
        }

        private bool IsDictionaryField()
        {
            if (this.fieldInfo == null)
                return false;

            Type fieldType = this.fieldInfo.FieldType;
            return fieldType.IsGenericType && fieldType.GetGenericTypeDefinition() == typeof(Dictionary<,>);
        }

        // True for entries, keys and values of this drawer's dictionary, but not for the dictionary itself.
        // Each ".Array.data[" segment is checked, since the dictionary can sit inside an element of another list.
        private bool IsInsideDictionary(SerializedProperty property)
        {
            if (!this.IsDictionaryField())
                return false;

            string path = property.propertyPath;
            string fieldName = this.fieldInfo.Name;
            int segmentIndex = path.IndexOf(ARRAY_DATA_SEGMENT, StringComparison.Ordinal);

            while (segmentIndex != NOT_FOUND)
            {
                // Text before the segment ends with our field name, so the segment indexes our entries
                if (this.EndsWithFieldName(path, segmentIndex, fieldName))
                    return true;

                segmentIndex = path.IndexOf(ARRAY_DATA_SEGMENT, segmentIndex + 1, StringComparison.Ordinal);
            }

            return false;
        }

        private bool EndsWithFieldName(string path, int length, string fieldName)
        {
            if (length < fieldName.Length)
                return false;

            int start = length - fieldName.Length;
            if (string.CompareOrdinal(path, start, fieldName, 0, fieldName.Length) != 0)
                return false;

            // Whole path element only, so a field "dict" doesn't match "myDict"
            return start == 0 || path[start - 1] == PATH_SEPARATOR;
        }

        // Order has no meaning in a dictionary, and reordering would change which duplicate wins
        protected override bool IsDraggable()
        {
            return false;
        }

        protected override void OnBeforeDrawList(SerializedProperty property, ListState state)
        {
            this.UpdateDisplayOrder(property, state);

            this.duplicateIndices = noIndices;
            this.nullKeyIndices = noIndices;

            // The API throws on multi-selection, so markers are skipped there
            if (property.serializedObject.isEditingMultipleObjects)
                return;

            // Indices are serialized array positions, not row positions; rows map to them in DrawElement
            DictionaryIgnoredEntries ignored = property.GetDictionaryIgnoredEntries();

            if (ignored.duplicateEntryIndices != null)
                this.duplicateIndices = ignored.duplicateEntryIndices;

            if (ignored.nullKeyEntryIndices != null)
                this.nullKeyIndices = ignored.nullKeyEntryIndices;
        }

        protected override float GetElementHeight(SerializedProperty arrayProperty, int index, ListState state)
        {
            // Row may already be gone after this frame's removal
            if (index >= arrayProperty.arraySize)
                return EditorGUIUtility.singleLineHeight;

            int arrayIndex = this.ToArrayIndex(state, index, arrayProperty.arraySize);

            SerializedProperty element = arrayProperty.GetArrayElementAtIndex(arrayIndex);
            SerializedProperty keyProperty = element.FindPropertyRelative(KEY_PROPERTY_NAME);
            SerializedProperty valueProperty = element.FindPropertyRelative(VALUE_PROPERTY_NAME);

            if (keyProperty == null || valueProperty == null)
                return base.GetElementHeight(arrayProperty, arrayIndex, state);

            // Row is as tall as the taller of the two columns
            float keyHeight = EditorGUI.GetPropertyHeight(keyProperty, GUIContent.none, true);
            float valueHeight = EditorGUI.GetPropertyHeight(valueProperty, GUIContent.none, true);

            return Mathf.Max(keyHeight, valueHeight) + SPACING;
        }

        protected override void DrawElement(Rect rect, SerializedProperty arrayProperty, int index, ListState state)
        {
            if (index >= arrayProperty.arraySize)
                return;

            // index is the row on screen; everything below works on the entry it shows
            int arrayIndex = this.ToArrayIndex(state, index, arrayProperty.arraySize);

            SerializedProperty element = arrayProperty.GetArrayElementAtIndex(arrayIndex);
            SerializedProperty keyProperty = element.FindPropertyRelative(KEY_PROPERTY_NAME);
            SerializedProperty valueProperty = element.FindPropertyRelative(VALUE_PROPERTY_NAME);

            // Unexpected entry layout, fall back to drawing the whole entry
            if (keyProperty == null || valueProperty == null)
            {
                base.DrawElement(rect, arrayProperty, arrayIndex, state);
                return;
            }

            Rect fieldRect;
            Rect removeRect;
            this.GetRowRects(rect, out fieldRect, out removeRect);

            InlineDictionaryAttribute attr = this.attribute as InlineDictionaryAttribute;
            float keyWidthRatio = attr != null ? attr.keyWidthRatio : InlineDictionaryAttribute.DEFAULT_KEY_WIDTH_RATIO;

            // Icon column is always reserved so keys stay aligned whether or not a row is marked
            Rect iconRect = new Rect(fieldRect.x, fieldRect.y, WARNING_ICON_WIDTH, EditorGUIUtility.singleLineHeight);
            float columnsX = iconRect.xMax;
            float columnsWidth = fieldRect.xMax - columnsX;
            float keyWidth = (columnsWidth - SPACING) * keyWidthRatio;

            Rect keyRect = new Rect(columnsX, fieldRect.y, keyWidth, fieldRect.height);
            Rect valueRect = new Rect(keyRect.xMax + SPACING, fieldRect.y, columnsWidth - keyWidth - SPACING, fieldRect.height);

            keyRect = this.ApplyFoldoutOffset(keyRect, keyProperty);
            valueRect = this.ApplyFoldoutOffset(valueRect, valueProperty);

            this.DrawIgnoredMarker(iconRect, arrayIndex);

            EditorGUI.PropertyField(keyRect, keyProperty, GUIContent.none, true);
            EditorGUI.PropertyField(valueRect, valueProperty, GUIContent.none, true);

            this.DrawRemoveButton(removeRect, arrayIndex, state);
        }

        private static MethodInfo FindSortedIndicesMethod()
        {
            Type[] parameterTypes = new Type[] { typeof(int), typeof(bool) };
            return typeof(SerializedProperty).GetMethod(SORTED_INDICES_METHOD_NAME, BindingFlags.Instance | BindingFlags.NonPublic, null, parameterTypes, null);
        }

        private void UpdateDisplayOrder(SerializedProperty property, ListState state)
        {
            int arraySize = property.arraySize;
            bool countChanged = state.displayOrder == null || state.displayOrder.Length != arraySize;

            // Sorting only on Layout keeps every event of a frame on the same rows, and skipping it while
            // typing stops the edited row from jumping (focus would land on another entry). A count change
            // can't wait, the old map would point past the array.
            if (!countChanged && (Event.current.type != EventType.Layout || EditorGUIUtility.editingTextField))
                return;

            state.displayOrder = this.GetSortedOrder(property, arraySize);
        }

        private int[] GetSortedOrder(SerializedProperty property, int arraySize)
        {
            // Without the internal method, or on multi-selection where Unity's dictionary helpers throw,
            // rows stay in array order
            if (sortedIndicesMethod == null || property.serializedObject.isEditingMultipleObjects)
                return CreateArrayOrder(arraySize);

            // Unity's view sorts on the dictionary's ".Array" child, not on the field itself
            SerializedProperty entriesProperty = property.Copy();
            if (!entriesProperty.Next(true))
                return CreateArrayOrder(arraySize);

            object[] arguments = new object[] { arraySize, SORT_ASCENDING };
            int[] order = sortedIndicesMethod.Invoke(entriesProperty, arguments) as int[];

            // Unexpected result shape, likely a changed internal API
            if (order == null || order.Length != arraySize)
                return CreateArrayOrder(arraySize);

            return order;
        }

        // Identity map instead of null, so a count check alone tells whether a re-sort is needed
        private static int[] CreateArrayOrder(int arraySize)
        {
            int[] order = new int[arraySize];
            for (int i = 0; i < arraySize; i++)
            {
                order[i] = i;
            }

            return order;
        }

        private int ToArrayIndex(ListState state, int rowIndex, int arraySize)
        {
            int[] order = state.displayOrder;

            // Map not built yet or from before an add/remove this frame, fall back to array order
            if (order == null || order.Length != arraySize || rowIndex >= order.Length)
                return rowIndex;

            return order[rowIndex];
        }

        private void DrawIgnoredMarker(Rect iconRect, int index)
        {
            string tooltip = null;

            if (Array.IndexOf(this.duplicateIndices, index) != NOT_FOUND)
            {
                tooltip = DUPLICATE_KEY_TOOLTIP;
            }
            else if (Array.IndexOf(this.nullKeyIndices, index) != NOT_FOUND)
            {
                tooltip = NULL_KEY_TOOLTIP;
            }

            if (tooltip == null)
                return;

            GUI.Label(iconRect, EditorGUIUtility.TrIconContent(WARNING_ICON_NAME, tooltip));
        }
    }
}
