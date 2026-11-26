/*
 * CustomUI
 * ©Tomas Gut, 2025, All rights reserved.
 */

using System;
using UnityEngine;

namespace CustomUI.Data
{
    /// <summary>
    /// Per-state colors driving an Interactable's color transition.
    /// </summary>
    [Serializable]
    public struct CustomColorBlock : IEquatable<CustomColorBlock>
    {
        [SerializeField] private Color normalColorValue;
        [SerializeField] private Color highlightedColorValue;
        [SerializeField] private Color pressedColorValue;
        [SerializeField] private Color selectedColorValue;
        [SerializeField] private Color lockedColorValue;
        [SerializeField] private Color disabledColorValue;

        [Range(1, 5), SerializeField] private float colorMultiplierValue;
        [SerializeField] private float fadeDurationValue;

        /// <summary>
        /// Color while idle.
        /// </summary>
        public Color normalColor
        {
            get { return this.normalColorValue; }
            set { this.normalColorValue = value; }
        }

        /// <summary>
        /// Color while hovered or navigated to.
        /// </summary>
        public Color highlightedColor
        {
            get { return this.highlightedColorValue; }
            set { this.highlightedColorValue = value; }
        }

        /// <summary>
        /// Color while held down.
        /// </summary>
        public Color pressedColor
        {
            get { return this.pressedColorValue; }
            set { this.pressedColorValue = value; }
        }

        /// <summary>
        /// Color while selected.
        /// </summary>
        public Color selectedColor
        {
            get { return this.selectedColorValue; }
            set { this.selectedColorValue = value; }
        }
        
        /// <summary>
        /// Color while locked — visible but not usable.
        /// </summary>
        public Color lockedColor
        {
            get { return this.lockedColorValue; }
            set { this.lockedColorValue = value; }
        }

        /// <summary>
        /// Color while disabled.
        /// </summary>
        public Color disabledColor
        {
            get { return this.disabledColorValue; }
            set { this.disabledColorValue = value; }
        }

        /// <summary>
        /// Scales every state color, so a color can go brighter than its base value.
        /// </summary>
        public float colorMultiplier
        {
            get { return this.colorMultiplierValue; }
            set { this.colorMultiplierValue = value; }
        }

        /// <summary>
        /// Seconds a fade between two states takes.
        /// </summary>
        public float fadeDuration
        {
            get { return this.fadeDurationValue; }
            set { this.fadeDurationValue = value; }
        }

        /// <summary>
        /// Code generated fallback block, used when no style asset is assigned.
        /// </summary>
        public static CustomColorBlock defaultColorBlock;

        static CustomColorBlock()
        {
            defaultColorBlock = new CustomColorBlock
            {
                normalColorValue = new Color32(255, 255, 255, 255),
                highlightedColorValue = new Color32(245, 245, 245, 255),
                pressedColorValue = new Color32(200, 200, 200, 255),
                selectedColorValue = new Color32(245, 245, 245, 255),
                lockedColorValue = new Color32(200, 200, 200, 128),
                disabledColorValue = new Color32(200, 200, 200, 128),
                colorMultiplier = 1.0f,
                fadeDuration = 0.1f
            };
        }

        public override bool Equals(object obj)
        {
            if (!(obj is CustomColorBlock))
                return false;

            return Equals((CustomColorBlock)obj);
        }

        public bool Equals(CustomColorBlock other)
        {
            return this.normalColor == other.normalColor && this.highlightedColor == other.highlightedColor &&
                   this.pressedColor == other.pressedColor && this.selectedColor == other.selectedColor &&
                   this.lockedColorValue == other.lockedColorValue && this.disabledColor == other.disabledColor &&
                   CustomMathfUtils.ApproximatelyAbsolute(this.colorMultiplier, other.colorMultiplier) &&
                   CustomMathfUtils.ApproximatelyAbsolute(this.fadeDuration, other.fadeDuration);
        }

        public static bool operator ==(CustomColorBlock point1, CustomColorBlock point2)
        {
            return point1.Equals(point2);
        }

        public static bool operator !=(CustomColorBlock point1, CustomColorBlock point2)
        {
            return !point1.Equals(point2);
        }

        public override int GetHashCode()
        {
            return base.GetHashCode();
        }
    }
}