/*
 * Custom UI
 * ©Tomas Gut, 2025, All rights reserved.
 */

using UnityEngine;

namespace CustomUI.Attributes
{
    /// <summary>
    /// Draws a serialized <see cref="System.Collections.Generic.Dictionary{TKey, TValue}"/> inline at full width,
    /// like <see cref="InlineListAttribute"/>, with key and value side by side and no element label.
    /// Duplicate and null keys are marked, since Unity ignores those entries at runtime.
    /// </summary>
    public class InlineDictionaryAttribute : PropertyAttribute
    {
        public const float DEFAULT_KEY_WIDTH_RATIO = 0.35f;
        private const float MIN_KEY_WIDTH_RATIO = 0.1f;
        private const float MAX_KEY_WIDTH_RATIO = 0.9f;

        // Share of the row width given to the key column
        public readonly float keyWidthRatio;

        public InlineDictionaryAttribute() : base(true)
        {
            this.keyWidthRatio = DEFAULT_KEY_WIDTH_RATIO;
        }

        public InlineDictionaryAttribute(float keyWidthRatio) : base(true)
        {
            this.keyWidthRatio = Mathf.Clamp(keyWidthRatio, MIN_KEY_WIDTH_RATIO, MAX_KEY_WIDTH_RATIO);
        }
    }
}
