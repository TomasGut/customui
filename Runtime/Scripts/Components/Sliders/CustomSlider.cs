/*
 * CustomUI
 * ©Tomas Gut, 2025, All rights reserved.
 */

using System.Collections.Generic;
using System;

using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

using CustomUI.Core;
using CustomUI.Utils;

namespace CustomUI.Components
{
    [RequireComponent(typeof(RectTransform))]
    [AddComponentMenu("Custom UI/Custom Slider")]
    public class CustomSlider : CustomInteractable, IDragHandler, IInitializePotentialDragHandler
    {
        private const float FLOAT_STEP = 0.01f;
        private const string FLOAT_FORMAT = "0.00";
        private const string INT_FORMAT = "0";

        private static readonly int MaxValueProp = Shader.PropertyToID("_MaxValue");
        private static readonly int MinValueProp = Shader.PropertyToID("_MinValue");
        private static readonly int IsHorizontalFillProp = Shader.PropertyToID("_IsHorizontalFill");

        [Tooltip("Optional. Leave empty for a handle-less slider.")]
        [SerializeField] private RectTransform handleRect;
        [SerializeField] private Image fillImage;
        [SerializeField] private AxisType axisValue = AxisType.Horizontal;
        [SerializeField] private float valueValue = 0.5f;
        [SerializeField] private float minValue = 0;
        [SerializeField] private float maxValue = 1;
        [SerializeField] private bool stepToInt = false;
        [SerializeField] private int stepIntSize = 1;
        [SerializeField] private TMP_Text valueText;

        /// <summary>
        /// Axis the slider fills along. Changing it rebuilds the fill material and handle placement.
        /// </summary>
        public AxisType axis
        {
            get => this.axisValue;
            set
            {
                if (!EqualityComparer<AxisType>.Default.Equals(this.axisValue, value))
                {
                    this.axisValue = value;
                    SetVisuals();
                    UpdateVisuals();
                }
            }
        }

        /// <summary>
        /// Lower bound. Setting it re-clamps the current value.
        /// </summary>
        public float min
        {
            get => this.minValue;
            set
            {
                if (!EqualityComparer<float>.Default.Equals(this.minValue, value))
                {
                    this.minValue = value;
                    Set(this.valueValue);
                    UpdateVisuals();
                }
            }
        }

        /// <summary>
        /// Upper bound. Setting it re-clamps the current value.
        /// </summary>
        public float max
        {
            get => this.maxValue;
            set
            {
                if (!EqualityComparer<float>.Default.Equals(this.maxValue, value))
                {
                    this.maxValue = value;
                    Set(this.valueValue);
                    UpdateVisuals();
                }
            }
        }

        /// <summary>
        /// Current value, already clamped and stepped. Read only, use Set to change it.
        /// </summary>
        public virtual float value => this.valueValue;

        /// <summary>
        /// Current value remapped to 0..1 across min and max.
        /// </summary>
        public float normalized => Mathf.InverseLerp(this.min, this.max, this.valueValue);

        public Action<float> onValueChanged;
        public Action slidingEnded;

        private RectTransform handlesContainer;
        // Grab point inside the handle, so dragging does not snap the handle's center to the cursor
        private Vector2 offset = Vector2.zero;

        // Only ever touched through its own methods, so the compiler sees no assignment
#pragma warning disable 649
        private DrivenRectTransformTracker tracker;
#pragma warning restore 649

#if UNITY_EDITOR
        protected override void OnValidate()
        {
            base.OnValidate();

            if (this.stepToInt)
            {
                this.minValue = Mathf.Round(this.minValue);
                this.maxValue = Mathf.Round(this.maxValue);
            }
        }
#endif

        protected override void Awake()
        {
            base.Awake();

            if (!object.ReferenceEquals(this.fillImage, null))
            {
                this.fillImage.material = Instantiate(this.fillImage.material);
            }

            SetVisuals();
            UpdateCachedReferences();
        }

        protected override void Start()
        {
            base.Start();

            Set(this.valueValue);
            UpdateVisuals();
        }

        public override void OnPointerDown(PointerEventData eventData)
        {
            if (!MayDrag(eventData))
                return;

            base.OnPointerDown(eventData);

            this.offset = Vector2.zero;

            bool clickedOnHandle = this.handleRect != null && RectTransformUtility.RectangleContainsScreenPoint(this.handleRect, eventData.pointerPressRaycast.screenPosition, eventData.enterEventCamera);

            if (clickedOnHandle)
            {
                Vector2 localMousePos;
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(this.handleRect, eventData.pointerPressRaycast.screenPosition, eventData.pressEventCamera, out localMousePos))
                    this.offset = localMousePos;
            }
            else
            {
                // No handle, or the click missed it, so jump the value to the clicked point
                UpdateDrag(eventData);
            }
        }

        public override void OnPointerUp(PointerEventData eventData)
        {
            base.OnPointerUp(eventData);

            this.slidingEnded?.Invoke();
        }

        public virtual void OnDrag(PointerEventData eventData)
        {
            if (!MayDrag(eventData))
                return;
            UpdateDrag(eventData);
        }

        /// <summary>
        /// Sets the value from a 0..1 input, mapped onto min and max.
        /// </summary>
        /// <param name="sendCallback">Pass false to move the slider without firing onValueChanged.</param>
        public void SetNormalizedValue(float inputNormalizedValue, bool sendCallback = true)
            => Set(Mathf.Lerp(this.minValue, this.maxValue, inputNormalizedValue), sendCallback);

        /// <summary>
        /// Clamps and steps the input, then applies it. A value equal to the current one is ignored.
        /// </summary>
        /// <param name="newValue">Requested value, before clamping and stepping.</param>
        /// <param name="sendCallback">Pass false to move the slider without firing onValueChanged.</param>
        public virtual void Set(float newValue, bool sendCallback = true)
        {
            newValue = Mathf.Clamp(newValue, this.min, this.max);
            newValue = CustomMathfUtils.RoundStep(newValue, this.stepToInt ? this.stepIntSize : FLOAT_STEP);

            if (CustomMathfUtils.ApproximatelyAbsolute(this.valueValue, newValue))
                return;

            this.valueValue = newValue;
            UpdateVisuals();
            if (sendCallback)
            {
                this.onValueChanged?.Invoke(newValue);
            }
        }

        protected override bool RedirectNavigationToChild(Vector2 direction)
        {
            float rawDir = this.axisValue == AxisType.Vertical ? direction.y : direction.x;
            float newValue = this.valueValue + (this.stepToInt ? rawDir * this.stepIntSize : rawDir * FLOAT_STEP);
            newValue = Mathf.Clamp(newValue, this.min, this.max);

            bool changed = !CustomMathfUtils.ApproximatelyAbsolute(this.valueValue, newValue);
            Set(newValue, changed);

            return changed;
        }

        protected override void OnRectTransformDimensionsChange()
        {
            base.OnRectTransformDimensionsChange();

            // Unity can call this before OnEnable, when our cached references are not resolved yet
            if (!IsActive())
                return;

            UpdateVisuals();
        }

        private void UpdateCachedReferences()
        {
            if (object.ReferenceEquals(this.handlesContainer, null) && !object.ReferenceEquals(this.fillImage, null))
            {
                this.handlesContainer = this.fillImage.GetComponent<RectTransform>();
            }
        }

        // Maps the pointer position onto the value range
        private void UpdateDrag(PointerEventData eventData)
        {
            float val = GetPointerPosNormalized(eventData);

            if (Mathf.Approximately(val, -1))
                return;

            Set(Mathf.Lerp(this.minValue, this.maxValue, val));
        }

        // Pushes the current value into the fill material, the label and the handle position
        private void UpdateVisuals()
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
                UpdateCachedReferences();
#endif

            this.tracker.Clear();

            float normalizedValue = this.normalized;

            if (!object.ReferenceEquals(this.fillImage, null))
            {
                this.fillImage.materialForRendering.SetFloat(MaxValueProp, normalizedValue);
            }

            UpdateText();

            if (this.handleRect == null)
                return;

            this.tracker.Add(this, this.handleRect, DrivenTransformProperties.Anchors);

            Vector2 size = this.rectTransform.rect.size;
            Vector2 pos;
            switch (this.axisValue)
            {
                case AxisType.Vertical:
                    pos = Vector2.up * normalizedValue * size.y;
                    break;
                case AxisType.Horizontal:
                default:
                    pos = Vector2.right * normalizedValue * size.x;
                    break;
            }

            this.handleRect.anchoredPosition = pos;
        }

        private bool MayDrag(PointerEventData eventData)
        {
            return IsActive() && IsInteractable() && eventData.button == PointerEventData.InputButton.Left;
        }

        public void OnInitializePotentialDrag(PointerEventData eventData)
        {
            eventData.useDragThreshold = false;
        }

        /// <summary>
        /// Pointer position along the active axis as 0..1, or -1 when it cannot be resolved.
        /// </summary>
        private float GetPointerPosNormalized(PointerEventData eventData)
        {
            RectTransform clickRect = this.handlesContainer;

            if (object.ReferenceEquals(clickRect, null) || clickRect.rect.size.x <= 0)
                return -1;

            Vector2 position = Vector2.zero;
            if (!CustomUiUtils.GetRelativeMousePositionForDrag(eventData, ref position))
                return -1;

            Vector2 localCursor;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(clickRect, position, eventData.pressEventCamera, out localCursor))
                return -1;

            localCursor -= clickRect.rect.position;

            switch (this.axisValue)
            {
                case AxisType.Vertical:
                    return Mathf.Clamp01((localCursor - this.offset).y / clickRect.rect.size.y);
                case AxisType.Horizontal:
                default:
                    return Mathf.Clamp01((localCursor - this.offset).x / clickRect.rect.size.x);
            }
        }

        private void UpdateText()
        {
            if (!object.ReferenceEquals(this.valueText, null))
            {
                this.valueText.text = this.valueValue.ToString(this.stepToInt ? INT_FORMAT : FLOAT_FORMAT);
            }
        }

        private void SetVisuals()
        {
            if (object.ReferenceEquals(this.fillImage, null))
                return;

            this.fillImage.materialForRendering.SetFloat(MinValueProp, 0);
            this.fillImage.materialForRendering.SetInteger(IsHorizontalFillProp, this.axisValue == AxisType.Horizontal ? 1 : 0);
        }
    }
}
