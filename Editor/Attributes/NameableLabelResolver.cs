/*
 * Custom UI
 * ©Tomas Gut, 2025, All rights reserved.
 */

using UnityEditor;
using UnityEngine;

namespace CustomUI.Editor.Core
{
    /// <summary>
    /// Shared label resolution for <see cref="CustomUI.Attributes.NameableElementsAttribute"/> and
    /// <see cref="CustomUI.Attributes.InlineListAttribute"/>. Label comes from the explicit
    /// property name, or the first <see cref="fallbackNames"/> entry that resolves.
    /// </summary>
    public static class NameableLabelResolver
    {
        private const string FALLBACK_NAME_1 = "name";
        private const string FALLBACK_NAME_2 = "label";
        private const string FALLBACK_NAME_3 = "title";
        private const string FALLBACK_NAME_4 = "type";
        private const string FALLBACK_NAME_5 = "id";
        private const string DEFAULT_DISPLAY_LABEL = "None";

        // Searched in order, first non-empty value wins
        private static readonly string[] fallbackNames = new string[]
        {
            FALLBACK_NAME_1,
            FALLBACK_NAME_2,
            FALLBACK_NAME_3,
            FALLBACK_NAME_4,
            FALLBACK_NAME_5,
        };

        public static string ResolveLabel(SerializedProperty property, string propertyName, GUIContent label)
        {
            // An object reference has no struct hierarchy, so its own name is the label
            if (property.propertyType == SerializedPropertyType.ObjectReference)
            {
                if (!object.ReferenceEquals(property.objectReferenceValue, null))
                    return property.objectReferenceValue.name;
            }
            else
            {
                // Deliberately exclusive: a named property that fails to resolve falls through
                // to the default label, never to a guessed one.
                if (!string.IsNullOrEmpty(propertyName))
                {
                    string resolved = ReadPropertyValue(property, propertyName);
                    if (!string.IsNullOrEmpty(resolved))
                        return resolved;
                }
                else
                {
                    for (int i = 0; i < fallbackNames.Length; i++)
                    {
                        string resolved = ReadPropertyValue(property, fallbackNames[i]);
                        if (!string.IsNullOrEmpty(resolved))
                            return resolved;
                    }
                }
            }

            // Fall back to Unity's own label, "Element X" in a list or the field's display name
            if (label != null && !string.IsNullOrEmpty(label.text))
                return label.text;

            return DEFAULT_DISPLAY_LABEL;
        }

        private static string ReadPropertyValue(SerializedProperty parent, string propertyName)
        {
            SerializedProperty target = parent.FindPropertyRelative(propertyName);
            if (target == null)
                return null;

            switch (target.propertyType)
            {
                case SerializedPropertyType.String:
                    return target.stringValue;
                case SerializedPropertyType.ObjectReference:
                    // ReferenceEquals sidesteps Unity's fake null, so a destroyed object
                    // is still read as a reference rather than as unassigned
                    if (object.ReferenceEquals(target.objectReferenceValue, null))
                        return null;
                    return target.objectReferenceValue.name;
                case SerializedPropertyType.Enum:
                    if (target.enumValueIndex < 0 || target.enumValueIndex >= target.enumDisplayNames.Length)
                        return null;
                    return target.enumDisplayNames[target.enumValueIndex];
                case SerializedPropertyType.Integer:
                    return target.intValue.ToString();
                case SerializedPropertyType.Float:
                    return target.floatValue.ToString();
                case SerializedPropertyType.Boolean:
                    return target.boolValue.ToString();
                default:
                    // A nested [Serializable] type, so recurse to pull a label out of it.
                    // The serialized tree is finite, so this terminates.
                    for (int i = 0; i < fallbackNames.Length; i++)
                    {
                        string nested = ReadPropertyValue(target, fallbackNames[i]);
                        if (!string.IsNullOrEmpty(nested))
                            return nested;
                    }
                    return null;
            }
        }
    }
}
