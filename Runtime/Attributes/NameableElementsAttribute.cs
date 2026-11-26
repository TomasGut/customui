/*
 * Custom UI
 * ©Tomas Gut, 2025, All rights reserved.
 */

using UnityEngine;

namespace CustomUI.Attributes
{
    /// <summary>
    /// Replaces the default "Element X" foldout label with the value of a child property.
    /// Without an explicit name, falls back to searching: name, label, title, type, id.
    /// </summary>
    public class NameableElementsAttribute : PropertyAttribute
    {
        public readonly string propertyName;

        public NameableElementsAttribute()
        {
            this.propertyName = null;
        }

        public NameableElementsAttribute(string propertyName)
        {
            this.propertyName = propertyName;
        }
    }
}
