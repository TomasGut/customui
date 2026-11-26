/*
 * CustomUI
 * ©Tomas Gut, 2025, All rights reserved.
 */

using System.Collections;
using System;

using UnityEngine;
using UnityEngine.EventSystems;

using CustomUI.Core;

namespace CustomUI.Components
{
    [RequireComponent(typeof(RectTransform))]
    [AddComponentMenu("Custom UI/Custom Button")]
    public class CustomButton : CustomInteractable, IPointerClickHandler
    {
        [Header("Button")]
        [SerializeField] private bool isLockedValue;
        [SerializeField] private bool isSelectableValue;
        [SerializeField] private bool isInputToggleable;

        public bool isSelectable 
        {
            get => this.isSelectableValue;
            set
            {
                this.isSelectableValue = value;

                if (value == false && base.currentCustomInteractionState == CustomInteractionState.Selected)
                {
                    SetSelected(false);
                }
            }
        }
        public bool isLocked => this.isLockedValue;

        public Action onClick;
        public Action onLockedClick;

        public override void Submit()
        {
            base.Submit();

            Clicked();
        }

        public virtual void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left)
                return;

            Submit();
        }

        private void Clicked()
        {
            if (!IsActive() || !IsInteractable())
                return;

            if (this.isLocked)
            {
                this.onLockedClick?.Invoke();
                return;
            }

            if (this.isSelectableValue)
            {
                this.SetSelected(!base.isSelected || !this.isInputToggleable);
            }
            else
            {
                StartCoroutine(ClickTransition());
            }

            UISystemProfilerApi.AddMarker("Button.onClick", this);
            this.onClick?.Invoke();
        }

        private IEnumerator ClickTransition()
        {
            DoStateTransition(CustomInteractionState.Selected, false);
            yield return new WaitForSeconds(0.1f);
            DoStateTransition(base.currentCustomInteractionState, false);
        }
    }
}
