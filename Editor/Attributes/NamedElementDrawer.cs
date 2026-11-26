 /*
 * Custom UI
 * ©Tomas Gut, 2025, All rights reserved.
 */

using UnityEditor;
using UnityEngine;

using CustomUI.Attributes;

namespace CustomUI.Editor.Core
{
    /// <summary>
    /// Drawer for <see cref="NameableElementsAttribute"/>, with two render paths:
    ///  - ObjectReference: a one-line ObjectField labelled with the referenced object's name.
    ///  - Anything with serialized children: a foldout labelled from
    ///    <see cref="NameableElementsAttribute.propertyName"/>, or the first fallback name
    ///    that resolves (see <see cref="NameableLabelResolver"/>).
    /// </summary>
    [CustomPropertyDrawer(typeof(NameableElementsAttribute))]
    public class NamedElementDrawer : PropertyDrawer
    {
        private const float SPACING = 2f;

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            string displayLabel = this.ResolveLabel(property, label);

            // No serialized children to expand, so there is nothing for a foldout to open
            if (property.propertyType == SerializedPropertyType.ObjectReference)
            {
                EditorGUI.PropertyField(
                    new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight),
                    property,
                    new GUIContent(displayLabel)
                );
                return;
            }

            Rect foldoutRect = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);

            property.isExpanded = EditorGUI.Foldout(foldoutRect, property.isExpanded, 
                                                    new GUIContent(displayLabel), true);

            if (!property.isExpanded)
                return;

            EditorGUI.indentLevel++;
            float y = position.y + EditorGUIUtility.singleLineHeight + SPACING;

            // Copy plus GetEndProperty walks every visible child without reflection.
            // NextVisible(true) descends once, then we stay at that depth.
            SerializedProperty iterator = property.Copy();
            SerializedProperty end = property.GetEndProperty();
            bool enterChildren = true;
            while (iterator.NextVisible(enterChildren) && !SerializedProperty.EqualContents(iterator, end))
            {
                enterChildren = false;
                float height = EditorGUI.GetPropertyHeight(iterator, true);
                EditorGUI.PropertyField(new Rect(position.x, y, position.width, height), iterator, true);
                y += height + SPACING;
            }

            EditorGUI.indentLevel--;
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            if (property.propertyType == SerializedPropertyType.ObjectReference)
                return EditorGUIUtility.singleLineHeight;

            if (!property.isExpanded)
                return EditorGUIUtility.singleLineHeight;

            float height = EditorGUIUtility.singleLineHeight + SPACING;

            SerializedProperty iterator = property.Copy();
            SerializedProperty end = property.GetEndProperty();
            bool enterChildren = true;
            while (iterator.NextVisible(enterChildren) && !SerializedProperty.EqualContents(iterator, end))
            {
                enterChildren = false;
                height += EditorGUI.GetPropertyHeight(iterator, true) + SPACING;
            }

            return height;
        }

        private string ResolveLabel(SerializedProperty property, GUIContent label)
        {
            NameableElementsAttribute attr = (NameableElementsAttribute)this.attribute;
            string propertyName = attr != null ? attr.propertyName : null;

            return NameableLabelResolver.ResolveLabel(property, propertyName, label);
        }
    }
}
