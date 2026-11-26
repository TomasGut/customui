/*
 * Custom UI
 * ©Tomas Gut, 2025, All rights reserved.
 */

using System.Collections.Generic;
using System;

using UnityEngine;
#if UNITY_LOCALIZATION 
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
#else
using TMPro;
#endif

using CustomUI.Core;
using UnityEngine.Serialization;

namespace CustomUI.Components
{
    [RequireComponent(typeof(RectTransform))]
    [AddComponentMenu("Custom UI/Custom Selector")]
    public class CustomSelector : CustomInteractable
    {
        [SerializeField] private AxisType axis;
        [SerializeField] private bool loopableValue;
        [SerializeField] private CustomButton decreaseButton;
        [SerializeField] private CustomButton increaseButton;
#if UNITY_LOCALIZATION
        [SerializeField] private CustomLocalizableText displayText;
#else
        [SerializeField] private TMP_Text displayText;
#endif

        public Action<int> onIndexChanged;

        public int currentIndex { get; private set; }
        public bool loopable
        {
            get => this.loopableValue;
            set => this.loopableValue = value;
        }
        
#if UNITY_LOCALIZATION
        private List<LocalizedString> options;
#else
        private List<string> options;
#endif

        protected override void Awake()
        {
            base.Awake();

#if UNITY_LOCALIZATION
            this.options = new List<LocalizedString>();
#else
            this.options = new List<string>();
#endif

            this.decreaseButton.onClick += () => DisplayOption(this.currentIndex - 1);
            this.increaseButton.onClick += () => DisplayOption(this.currentIndex + 1);
        }

        protected override void Start()
        {
            base.Start();

            if (this.options.Count > 0)
            {
                DisplayOption(this.currentIndex);
            }

            this.decreaseButton.isNavigable = false;
            this.increaseButton.isNavigable = false;
        }

#if UNITY_LOCALIZATION
        public void SetOptions(List<LocalizedString> newOptions)
        {
            this.options = newOptions;
            DisplayOption(0);
        }

        /// <summary>
        /// Appends an option. Does not refresh the display, call SetSelectedItem for that
        /// </summary>
        /// <param name="newLabel">Label shown for the option</param>
        /// <returns>Index assigned to the new option</returns>
        public int AddOption(LocalizedString newLabel)
        {
            this.options.Add(newLabel);
            return this.options.Count - 1;
        }
#else
        public void SetOptions(List<string> newOptions)
        {
            this.options = newOptions;
            DisplayOption(0);
        }

        /// <summary>
        /// Appends an option. Does not refresh the display, call SetSelectedItem for that
        /// </summary>
        /// <param name="newLabel">Label shown for the option</param>
        /// <returns>Index assigned to the new option</returns>
        public int AddOption(string newLabel)
        {
            this.options.Add(newLabel);
            return this.options.Count - 1;
        }
#endif

        public void RemoveOption(int indexToRemove)
        {
            this.options.RemoveAt(indexToRemove);
        }
        
        public void SetSelectedItem(int indexToSet) => DisplayOption(indexToSet);

        public void ClearOptions()
        {
            this.options.Clear();
            
#if UNITY_LOCALIZATION
            this.displayText.SetText(string.Empty);
#else
            this.displayText.text = string.Empty;
#endif
        }

        public override void SetInteractable(bool isInteractable)
        {
            base.SetInteractable(isInteractable);
            
            this.decreaseButton.SetInteractable(isInteractable);
            this.increaseButton.SetInteractable(isInteractable);
        }

        protected override bool RedirectNavigationToChild(Vector2 direction)
        {
            if ((this.axis == AxisType.Horizontal && (direction == Vector2.up || direction == Vector2.down))
                || (this.axis == AxisType.Vertical && (direction == Vector2.right || direction == Vector2.left)))
                return false;
            
            int lastIndex = this.currentIndex;
            int rawInput = this.axis == AxisType.Horizontal ? (int)direction.x : (int)direction.y;
            
            DisplayOption(this.currentIndex + rawInput);

            return lastIndex != this.currentIndex;
        }

        private void DisplayOption(int index)
        {
            this.currentIndex = this.loopable ? (index + this.options.Count) % this.options.Count 
                                            : Mathf.Clamp(index, 0, this.options.Count - 1);
            
#if UNITY_LOCALIZATION
            this.displayText.SetText(this.options[this.currentIndex]);
#else
            this.displayText.text = this.options[this.currentIndex];
#endif
            
            this.onIndexChanged?.Invoke(this.currentIndex);
        }
    }
}
