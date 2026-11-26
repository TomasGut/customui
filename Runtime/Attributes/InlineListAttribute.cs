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
    public class InlineListAttribute : PropertyAttribute
    {
        public readonly bool nameableElements;
        public readonly string nameProperty;

        public InlineListAttribute() : base(true)
        {
            this.nameableElements = false;
            this.nameProperty = null;
        }

        public InlineListAttribute(bool nameableElements) : base(true)
        {
            this.nameableElements = nameableElements;
            this.nameProperty = null;
        }

        // Explicit property name, implies naming
        public InlineListAttribute(string nameProperty) : base(true)
        {
            this.nameableElements = true;
            this.nameProperty = nameProperty;
        }
    }
}
