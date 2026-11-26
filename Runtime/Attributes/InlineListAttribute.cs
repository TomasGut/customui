/*
 * Custom UI
 * ©Tomas Gut, 2025, All rights reserved.
 */

using UnityEngine;

namespace CustomUI.Attributes
{
    /// <summary>
    /// Draws a list/array inline at full width with add, remove, reorder, collapse and size field.
    /// Optional element naming, since it can't be stacked with <see cref="NameableElementsAttribute"/>.
    /// </summary>
    public class InlineListAttribute : PropertyCollectionAttribute
    {
        public readonly bool nameableElements;
        public readonly string nameProperty;

        public InlineListAttribute()
        {
            this.nameableElements = false;
            this.nameProperty = null;
        }

        public InlineListAttribute(bool nameableElements)
        {
            this.nameableElements = nameableElements;
            this.nameProperty = null;
        }

        // Explicit property name, implies naming
        public InlineListAttribute(string nameProperty)
        {
            this.nameableElements = true;
            this.nameProperty = nameProperty;
        }
    }
}
