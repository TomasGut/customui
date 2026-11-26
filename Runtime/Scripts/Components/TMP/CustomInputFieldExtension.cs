/*
 * Custom UI
 * ©Tomas Gut, 2025, All rights reserved.
 */

using TMPro;
using UnityEngine;

using CustomUI.Core;
using UnityEngine.EventSystems;

namespace CustomUI.Components
{
    [RequireComponent(typeof(TMP_InputField))]
    [AddComponentMenu("Custom UI/Custom TMP InputField extension")]
    public class CustomInputFieldExtension : CustomInteractable
    {
        private TMP_InputField inputField;
        
        protected override void Awake()
        {
            base.Awake();
            
            this.inputField = this.GetComponent<TMP_InputField>();
            this.inputField.onSubmit.AddListener((string value) => Cancel());
        }

        public override void OnPointerEnter(PointerEventData eventData)
        {
            base.OnPointerEnter(eventData);

            CustomEventSystem.current.blockInput = true;
            
            this.inputField.Select();
        }

        public override void Cancel()
        {
            base.Cancel();
            
            CustomEventSystem.current.blockInput = false;
        }
    }
}
