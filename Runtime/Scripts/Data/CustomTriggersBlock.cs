/*
 * CustomUI
 * ©Tomas Gut, 2025, All rights reserved.
 */

using System;
using UnityEngine;

namespace CustomUI.Data
{
    /// <summary>
    /// Animator trigger names, plus the timing shared with the material transition, for each Interactable state.
    /// </summary>
    [Serializable]
    public struct CustomTriggersBlock : IEquatable<CustomTriggersBlock>
    {
        private const string DEFAULT_NORMAL_NAME = "_Normal";
        private const string DEFAULT_HIGHLIGHTED_NAME = "_Highlighted";
        private const string DEFAULT_PRESSED_NAME = "_Pressed";
        private const string DEFAULT_SELECTED_NAME = "_Selected";
        private const string DEFAULT_LOCKED_NAME = "_Locked";
        private const string DEFAULT_DISABLED_NAME = "_Disabled";
        private const float DEFAULT_DURATION = 0.1f;

        [SerializeField] private string normalValue;
        [SerializeField] private string highlightedTrigger;
        [SerializeField] private string pressedTrigger;
        [SerializeField] private string selectedTrigger;
        [SerializeField] private string lockedTrigger;
        [SerializeField] private string disabledTrigger;
        [SerializeField] private float fadeDurationValue;
        [SerializeField] private AnimationCurve transitionCurveValue;
        
        /// <summary>
        /// Code generated fallback block using the "_State" trigger naming convention.
        /// </summary>
        public static CustomTriggersBlock defaultTriggerBlock;

        static CustomTriggersBlock()
        {
            defaultTriggerBlock = new CustomTriggersBlock
            {
                normalValue = DEFAULT_NORMAL_NAME,
                highlightedTrigger = DEFAULT_HIGHLIGHTED_NAME,
                pressedTrigger = DEFAULT_PRESSED_NAME,
                selectedTrigger = DEFAULT_SELECTED_NAME,
                lockedTrigger = DEFAULT_LOCKED_NAME,
                disabledTrigger = DEFAULT_DISABLED_NAME,
                fadeDurationValue = DEFAULT_DURATION,
                transitionCurveValue = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f),
            };
        }

        /// <summary>
        /// Animator trigger fired on entering the normal state.
        /// </summary>
        public string normal
        {
            get { return this.normalValue; }
            set { this.normalValue = value; }
        }

        /// <summary>
        /// Animator trigger fired on entering the highlighted state.
        /// </summary>
        public string highlighted
        {
            get { return this.highlightedTrigger; }
            set { this.highlightedTrigger = value; }
        }

        /// <summary>
        /// Animator trigger fired on entering the pressed state.
        /// </summary>
        public string pressed
        {
            get { return this.pressedTrigger; }
            set { this.pressedTrigger = value; }
        }

        /// <summary>
        /// Animator trigger fired on entering the selected state.
        /// </summary>
        public string selected
        {
            get { return this.selectedTrigger; }
            set { this.selectedTrigger = value; }
        }
        
        /// <summary>
        /// Animator trigger fired on entering the locked state.
        /// </summary>
        public string locked
        {
            get { return this.lockedTrigger; }
            set { this.lockedTrigger = value; }
        }

        /// <summary>
        /// Animator trigger fired on entering the disabled state.
        /// </summary>
        public string disabled
        {
            get { return this.disabledTrigger; }
            set { this.disabledTrigger = value; }
        }
        
        /// <summary>
        /// Seconds a material transition takes. Animator triggers ignore this.
        /// </summary>
        public float duration
        {
            get { return this.fadeDurationValue; }
            set { this.fadeDurationValue = value; }
        }

        /// <summary>
        /// Easing applied to material transition progress (0..1). Null or empty means linear.
        /// </summary>
        public AnimationCurve transitionCurve
        {
            get { return this.transitionCurveValue; }
            set { this.transitionCurveValue = value; }
        }

        // Curve and duration are excluded on purpose: AnimationCurve has no cheap value-equality,
        // and only the trigger names make one block distinct from another.
        public bool Equals(CustomTriggersBlock other)
        {
            return normalValue == other.normalValue && highlightedTrigger == other.highlightedTrigger
                    && pressedTrigger == other.pressedTrigger && selectedTrigger == other.selectedTrigger 
                    && lockedTrigger == other.lockedTrigger && disabledTrigger == other.disabledTrigger;
        }

        public override bool Equals(object obj)
        {
            return obj is CustomTriggersBlock other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(normalValue, highlightedTrigger, pressedTrigger, selectedTrigger, lockedTrigger, disabledTrigger);
        }
    }
}