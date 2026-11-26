/*
 * CustomUI
 * ©Tomas Gut, 2025, All rights reserved.
 */

using System;

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CustomUI.Components
{
    public partial class CustomGridView : UIBehaviour, IInitializePotentialDragHandler, IBeginDragHandler,
                                            IEndDragHandler, IDragHandler, IScrollHandler, ICanvasElement, 
                                            ILayoutElement, ILayoutGroup
    {
        private const float POSITION_EPSILON = 0.0001f;

        [SerializeField] private RectTransform viewportValue;
        [SerializeField] private RectTransform contentValue;
        [SerializeField] private bool isSingleItemSelectionValue;

        [SerializeField] private ScrollRect.MovementType movementTypeValue = ScrollRect.MovementType.Clamped;
        [SerializeField] private float elasticityValue = 0.1f;
        [SerializeField] private bool hasInertiaValue = true;
        [SerializeField] private float decelerationRateValue = 0.135f;
        [SerializeField] private float scrollSensitivityValue = 1.0f;

        [SerializeField] private Scrollbar horizontalScrollbarValue;
        [SerializeField] private Scrollbar verticalScrollbarValue;
        [SerializeField] private ScrollRect.ScrollbarVisibility horScrollbarVisibilityValue;
        [SerializeField] private ScrollRect.ScrollbarVisibility verScrollbarVisibilityValue;
        [SerializeField] private float horScrollbarSpacingValue;
        [SerializeField] private float verScrollbarSpacingValue;

        public RectTransform content
        {
            get => this.contentValue;
            set => this.contentValue = value;
        }

        public RectTransform viewport
        {
            get => this.viewportValue;
            set
            {
                this.viewportValue = value;
                SetDirtyCaching();
            }
        }

        public ScrollRect.MovementType movementType
        {
            get => this.movementTypeValue;
            set => this.movementTypeValue = value;
        }

        public float elasticity
        {
            get => this.elasticityValue;
            set => this.elasticityValue = value;
        }

        /// <summary>
        /// Whether the content keeps coasting after a drag, slowing down by decelerationRate.
        /// </summary>
        public bool inertia
        {
            get => this.hasInertiaValue;
            set => this.hasInertiaValue = value;
        }

        /// <summary>
        /// Speed left after one second, so 0.5 halves it. Ignored unless inertia is on.
        /// </summary>
        public float decelerationRate
        {
            get => this.decelerationRateValue;
            set => this.decelerationRateValue = value;
        }

        public float scrollSensitivity
        {
            get => this.scrollSensitivityValue;
            set => this.scrollSensitivityValue = value;
        }

        public bool isSingleItemSelection
        {
            get => this.isSingleItemSelectionValue;
            set => this.isSingleItemSelectionValue = value;
        }

        public Scrollbar horizontalScrollbar
        {
            get => this.horizontalScrollbarValue;
            set
            {
                if (this.horizontalScrollbarValue)
                {
                    this.horizontalScrollbarValue.onValueChanged.RemoveListener(SetNormalizedHorizontal);
                }
                this.horizontalScrollbarValue = value;
                if (this.horizontalScrollbarValue)
                {
                    this.horizontalScrollbarValue.onValueChanged.AddListener(SetNormalizedHorizontal);
                }
                SetDirtyCaching();
            }
        }

        public Scrollbar verticalScrollbar
        {
            get => this.verticalScrollbarValue;
            set
            {
                if (this.verticalScrollbarValue)
                {
                    this.verticalScrollbarValue.onValueChanged.RemoveListener(SetNormalizedVertical);
                }
                this.verticalScrollbarValue = value;
                if (this.verticalScrollbarValue)
                {
                    this.verticalScrollbarValue.onValueChanged.AddListener(SetNormalizedVertical);
                }
                SetDirtyCaching();
            }
        }
        
        public virtual float minWidth => -1;
        public virtual float maxWidth => LayoutUtility.DefaultMaxSize;
        public virtual float preferredWidth => -1;
        public virtual float flexibleWidth => -1;
        public virtual float minHeight => -1;
        public virtual float maxHeight => LayoutUtility.DefaultMaxSize;
        public virtual float preferredHeight => -1;
        public virtual float flexibleHeight => -1;
        public virtual int layoutPriority => -1;

        /// <summary>Raised on every scroll position change, with the normalised position (0-1).</summary>
        public Action<Vector2> onValueChanged;

        private Vector2 pointerStartLocalCursor = Vector2.zero;
        private Vector2 contentStartPosition = Vector2.zero;

        private RectTransform viewRectValue;

        protected RectTransform viewRect
        {
            get
            {
                if (object.ReferenceEquals(this.viewRectValue, null))
                {
                    this.viewRectValue = this.viewportValue;
                }

                if (object.ReferenceEquals(this.viewRectValue, null))
                {
                    this.viewRectValue = (RectTransform)transform;
                }
                return this.viewRectValue;
            }
        }

        private Bounds contentBounds;
        private Bounds viewBounds;

        private Vector2 velocityValue;

        /// <summary>Current content velocity, in units per second.</summary>
        public Vector2 velocity
        {
            get => this.velocityValue;
            set => this.velocityValue = value;
        }

        private bool isDragging;
        private bool isScrolling;

        private Vector2 prevPosition = Vector2.zero;
        private Bounds prevContentBounds;
        private Bounds prevViewBounds;
        [NonSerialized] private bool hasRebuiltLayout = false;

        private RectTransform horizontalScrollbarRect;
        private RectTransform verticalScrollbarRect;
        private bool hSliderExpand;
        private bool vSliderExpand;
        private float hSliderSize;
        private float vSliderSize;

        [System.NonSerialized] private RectTransform rectTransValue;

        private RectTransform rectTrans
        {
            get
            {
                if (object.ReferenceEquals(this.rectTransValue, null))
                {
                    this.rectTransValue = GetComponent<RectTransform>();
                }
                return this.rectTransValue;
            }
        }

        private RectTransform scrollbarRect;

#pragma warning disable 649
        private DrivenRectTransformTracker m_Tracker;
#pragma warning restore 649

        protected CustomGridView() { }

#if UNITY_EDITOR
        protected override void OnValidate() => SetDirtyCaching();
#endif

        protected override void OnEnable()
        {
            base.OnEnable();

            if (this.horizontalScrollbarValue)
            {
                this.horizontalScrollbarValue.onValueChanged.AddListener(SetNormalizedHorizontal);
            }

            if (this.verticalScrollbarValue)
            {
                this.verticalScrollbarValue.onValueChanged.AddListener(SetNormalizedVertical);
            }

            CanvasUpdateRegistry.RegisterCanvasElementForLayoutRebuild(this);
            SetDirty();
        }

        protected override void OnDisable()
        {
            CanvasUpdateRegistry.UnRegisterCanvasElementForRebuild(this);

            if (this.horizontalScrollbarValue)
            {
                this.horizontalScrollbarValue.onValueChanged.RemoveListener(SetNormalizedHorizontal);
            }

            if (this.verticalScrollbarValue)
            {
                this.verticalScrollbarValue.onValueChanged.RemoveListener(SetNormalizedVertical);
            }

            this.isDragging = false;
            this.isScrolling = false;
            this.hasRebuiltLayout = false;
            this.m_Tracker.Clear();
            this.velocityValue = Vector2.zero;
            LayoutRebuilder.MarkLayoutForRebuild(this.rectTrans);
            base.OnDisable();
        }

        protected override void OnRectTransformDimensionsChange() => SetDirty();

        protected virtual void LateUpdate()
        {
            if (!this.contentValue)
                return;

            EnsureLayoutHasRebuilt();
            UpdateBounds();

            float deltaTime = Time.unscaledDeltaTime;
            Vector2 offset = CalculateOffset(Vector2.zero);

            if (deltaTime > 0f)
            {
                if (!this.isDragging && (offset != Vector2.zero || this.velocityValue != Vector2.zero))
                {
                    Vector2 position = this.contentValue.anchoredPosition;
                    for (int axis = 0; axis < 2; axis++)
                    {
                        if (this.movementTypeValue == ScrollRect.MovementType.Elastic && offset[axis] != 0)
                        {
                            float speed = this.velocityValue[axis];
                            float smoothTime = this.isScrolling ? this.elasticityValue * 3f : this.elasticityValue;
                            position[axis] = Mathf.SmoothDamp(this.contentValue.anchoredPosition[axis],
                                                            this.contentValue.anchoredPosition[axis] + offset[axis],
                                                            ref speed, smoothTime, Mathf.Infinity, deltaTime);
                            if (Mathf.Abs(speed) < 1)
                            {
                                speed = 0;
                            }
                            this.velocityValue[axis] = speed;
                        }
                        else if (this.hasInertiaValue)
                        {
                            this.velocityValue[axis] *= Mathf.Pow(this.decelerationRateValue, deltaTime);
                            if (Mathf.Abs(this.velocityValue[axis]) < 1)
                            {
                                this.velocityValue[axis] = 0;
                            }
                            position[axis] += this.velocityValue[axis] * deltaTime;
                        }
                        else
                        {
                            this.velocityValue[axis] = 0;
                        }
                    }

                    if (this.movementTypeValue == ScrollRect.MovementType.Clamped)
                    {
                        offset = CalculateOffset(position - this.contentValue.anchoredPosition);
                        position += offset;

                        // Kill the leftover inertia at the boundary. Left alone it keeps pushing into
                        // the edge and fights input in the opposite direction until it decays.
                        for (int axis = 0; axis < 2; axis++)
                        {
                            if (offset[axis] <= 0f)
                                continue;
                            
                            this.velocityValue[axis] = 0f;
                        }
                    }

                    SetContentAnchoredPosition(position);
                }

                if (this.isDragging && this.hasInertiaValue)
                {
                    Vector3 newVelocity = (this.contentValue.anchoredPosition - this.prevPosition) / deltaTime;
                    this.velocityValue = Vector3.Lerp(this.velocityValue, newVelocity, deltaTime * 10f);
                }
            }

            bool positionChanged = (this.contentValue.anchoredPosition - this.prevPosition).sqrMagnitude > POSITION_EPSILON;
            bool viewChanged = !ApproximatelyEqual(this.viewBounds, this.prevViewBounds);
            bool contentChanged = !ApproximatelyEqual(this.contentBounds, this.prevContentBounds);

            if (positionChanged || viewChanged || contentChanged)
            {
                UpdateScrollbars(offset);
                UISystemProfilerApi.AddMarker("GridView.value", this);
                this.onValueChanged?.Invoke(this.normalizedPosition);
                RefreshActiveFromContent();
                UpdatePrevData();
            }

            UpdateScrollbarVisibility();
            this.isScrolling = false;
        }

        public virtual void Rebuild(CanvasUpdate executing)
        {
            if (executing == CanvasUpdate.Prelayout)
                UpdateCachedData();

            if (executing == CanvasUpdate.PostLayout)
            {
                UpdateBounds();
                UpdateScrollbars(Vector2.zero);
                UpdatePrevData();
                this.hasRebuiltLayout = true;
            }
        }

        public virtual void LayoutComplete() { }

        public virtual void GraphicUpdateComplete() { }

        public override bool IsActive() => base.IsActive() && !object.ReferenceEquals(this.contentValue, null);

        /// <summary>Zeroes the velocity, stopping any inertia mid-coast.</summary>
        public virtual void StopMovement() => this.velocityValue = Vector2.zero;

        public virtual void OnScroll(PointerEventData data)
        {
            if (!IsActive())
                return;

            EnsureLayoutHasRebuilt();
            UpdateBounds();

            // A grid scrolls freely, so a wheel delta drives both axes at once
            Vector2 delta = data.scrollDelta;
            delta.y *= -1;

            if (data.IsScrolling())
            {
                this.isScrolling = true;
            }

            Vector2 position = this.contentValue.anchoredPosition + delta * this.scrollSensitivityValue;
            if (this.movementTypeValue == ScrollRect.MovementType.Clamped)
            {
                position += CalculateOffset(position - this.contentValue.anchoredPosition);
            }

            SetContentAnchoredPosition(position);
            UpdateBounds();
        }

        public virtual void OnInitializePotentialDrag(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left)
                return;
            this.velocityValue = Vector2.zero;
        }

        public virtual void OnBeginDrag(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || !IsActive())
                return;

            UpdateBounds();
            this.pointerStartLocalCursor = Vector2.zero;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(this.viewRect, eventData.position,
                                                                    eventData.pressEventCamera, out this.pointerStartLocalCursor);
            this.contentStartPosition = this.contentValue.anchoredPosition;
            this.isDragging = true;
        }

        public virtual void OnEndDrag(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left)
                return;
            this.isDragging = false;
        }

        public virtual void OnDrag(PointerEventData eventData)
        {
            if (!this.isDragging || eventData.button != PointerEventData.InputButton.Left || !IsActive())
                return;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(this.viewRect, eventData.position,
                                                                        eventData.pressEventCamera, out Vector2 localCursor))
                return;

            UpdateBounds();

            Vector2 pointerDelta = localCursor - this.pointerStartLocalCursor;
            Vector2 position = this.contentStartPosition + pointerDelta;
            Vector2 offset = CalculateOffset(position - this.contentValue.anchoredPosition);
            position += offset;

            if (this.movementTypeValue == ScrollRect.MovementType.Elastic)
            {
                if (offset.x != 0) position.x -= RubberDelta(offset.x, this.viewBounds.size.x);
                if (offset.y != 0) position.y -= RubberDelta(offset.y, this.viewBounds.size.y);
            }

            SetContentAnchoredPosition(position);
        }

        protected virtual void SetContentAnchoredPosition(Vector2 position)
        {
            if (position == this.contentValue.anchoredPosition)
                return;
            
            this.contentValue.anchoredPosition = position;
            UpdateBounds();
        }

        protected void UpdateBounds()
        {
            this.viewBounds = new Bounds(this.viewRect.rect.center, this.viewRect.rect.size);
            this.contentBounds = GetBounds();

            if (object.ReferenceEquals(this.contentValue, null))
                return;

            Vector3 contentSize = this.contentBounds.size;
            Vector3 contentPos = this.contentBounds.center;
            Vector2 contentPivot = this.contentValue.pivot;
            CustomScrollView.AdjustBounds(ref this.viewBounds, ref contentPivot, ref contentSize, ref contentPos);
            this.contentBounds.size = contentSize;
            this.contentBounds.center = contentPos;

            if (this.movementTypeValue == ScrollRect.MovementType.Clamped)
            {
                Vector2 delta = Vector2.zero;

                if (this.viewBounds.max.x > this.contentBounds.max.x)
                {
                    delta.x = Math.Min(this.viewBounds.min.x - this.contentBounds.min.x, this.viewBounds.max.x - this.contentBounds.max.x);
                }
                else if (this.viewBounds.min.x < this.contentBounds.min.x)
                {
                    delta.x = Math.Max(this.viewBounds.min.x - this.contentBounds.min.x, this.viewBounds.max.x - this.contentBounds.max.x);
                }

                if (this.viewBounds.min.y < this.contentBounds.min.y)
                {
                    delta.y = Math.Max(this.viewBounds.min.y - this.contentBounds.min.y, this.viewBounds.max.y - this.contentBounds.max.y);
                }
                else if (this.viewBounds.max.y > this.contentBounds.max.y)
                {
                    delta.y = Math.Min(this.viewBounds.min.y - this.contentBounds.min.y, this.viewBounds.max.y - this.contentBounds.max.y);
                }

                if (delta.sqrMagnitude > float.Epsilon)
                {
                    Vector3 ap = this.contentValue.anchoredPosition + delta;
                    CustomScrollView.AdjustBounds(ref this.viewBounds, ref contentPivot, ref contentSize, ref ap);
                }
            }
        }

        private readonly Vector3[] m_Corners = new Vector3[4];

        private Bounds GetBounds()
        {
            if (object.ReferenceEquals(this.contentValue, null))
                return new Bounds();
            
            this.contentValue.GetWorldCorners(this.m_Corners);
            Matrix4x4 mat = this.viewRect.worldToLocalMatrix;
            return CustomScrollView.InternalGetBounds(this.m_Corners, ref mat);
        }

        private Vector2 CalculateOffset(Vector2 delta)
        {
            // Both axes are always live here, unlike the single-axis scroll view
            return CustomScrollView.InternalCalculateOffset(ref this.viewBounds, ref this.contentBounds,
                                                            true, true, this.movementTypeValue, ref delta);
        }

        protected void UpdatePrevData()
        {
            this.prevPosition = object.ReferenceEquals(this.contentValue, null) ? Vector2.zero : this.contentValue.anchoredPosition;
            this.prevViewBounds = this.viewBounds;
            this.prevContentBounds = this.contentBounds;
        }

        public Vector2 normalizedPosition
        {
            get => new Vector2(GetNormalizedPositionOnAxis(0), GetNormalizedPositionOnAxis(1));
            set
            {
                SetNormalizedPosition(value.x, 0);
                SetNormalizedPosition(value.y, 1);
            }
        }

        private float GetNormalizedPositionOnAxis(int axis)
        {
            UpdateBounds();
            
            if (this.contentBounds.size[axis] <= this.viewBounds.size[axis] || Mathf.Approximately(this.contentBounds.size[axis], this.viewBounds.size[axis]))
                return this.viewBounds.min[axis] > this.contentBounds.min[axis] ? 1f : 0f;

            return (this.viewBounds.min[axis] - this.contentBounds.min[axis]) / (this.contentBounds.size[axis] - this.viewBounds.size[axis]);
        }

        private void SetNormalizedHorizontal(float value) => SetNormalizedPosition(value, 0);
        private void SetNormalizedVertical(float value) => SetNormalizedPosition(value, 1);

        protected virtual void SetNormalizedPosition(float value, int axis)
        {
            EnsureLayoutHasRebuilt();
            UpdateBounds();
            float hiddenLength = this.contentBounds.size[axis] - this.viewBounds.size[axis];
            float contentBoundsMinPos = this.viewBounds.min[axis] - value * hiddenLength;
            float newAnchoredPosition = this.contentValue.anchoredPosition[axis] + contentBoundsMinPos - this.contentBounds.min[axis];

            Vector3 ap = this.contentValue.anchoredPosition;
            if (Mathf.Abs(ap[axis] - newAnchoredPosition) > 0.01f)
            {
                ap[axis] = newAnchoredPosition;
                this.contentValue.anchoredPosition = ap;
                this.velocityValue[axis] = 0;
                UpdateBounds();
            }
        }

        private void UpdateScrollbars(Vector2 offset)
        {
            if (this.horizontalScrollbarValue && this.contentBounds.size.x > 0)
            {
                this.horizontalScrollbarValue.size = Mathf.Clamp01((this.viewBounds.size.x - Mathf.Abs(offset.x)) / this.contentBounds.size.x);
                this.horizontalScrollbarValue.value = GetNormalizedPositionOnAxis(0);
            }

            if (this.verticalScrollbarValue && this.contentBounds.size.y > 0)
            {
                this.verticalScrollbarValue.size = Mathf.Clamp01((this.viewBounds.size.y - Mathf.Abs(offset.y)) / this.contentBounds.size.y);
                this.verticalScrollbarValue.value = GetNormalizedPositionOnAxis(1);
            }
        }

        private void UpdateScrollbarVisibility()
        {
            bool hNeeded = this.contentBounds.size.x > this.viewBounds.size.x + 0.01f;
            bool vNeeded = this.contentBounds.size.y > this.viewBounds.size.y + 0.01f;
            UpdateOneScrollbarVisibility(hNeeded, this.horScrollbarVisibilityValue, this.horizontalScrollbarValue);
            UpdateOneScrollbarVisibility(vNeeded, this.verScrollbarVisibilityValue, this.verticalScrollbarValue);
        }

        private static void UpdateOneScrollbarVisibility(bool scrollingNeeded,
            ScrollRect.ScrollbarVisibility visibility, Scrollbar scrollbar)
        {
            if (!scrollbar)
                return;

            if (visibility == ScrollRect.ScrollbarVisibility.Permanent)
            {
                scrollbar.gameObject.SetActive(true);
            }
            else if (scrollbar.gameObject.activeSelf != scrollingNeeded)
            {
                scrollbar.gameObject.SetActive(scrollingNeeded);
            }
        }

        public virtual void CalculateLayoutInputHorizontal() { }

        public virtual void CalculateLayoutInputVertical() { }

        public virtual void SetLayoutHorizontal()
        {
            this.m_Tracker.Clear();
            UpdateCachedData();

            if (this.hSliderExpand || this.vSliderExpand)
            {
                this.m_Tracker.Add(this, this.viewRect, DrivenTransformProperties.Anchors |
                                                                DrivenTransformProperties.SizeDelta |
                                                                DrivenTransformProperties.AnchoredPosition);
                this.viewRect.anchorMin = Vector2.zero;
                this.viewRect.anchorMax = Vector2.one;
                this.viewRect.sizeDelta = Vector2.zero;
                this.viewRect.anchoredPosition = Vector2.zero;
                LayoutRebuilder.ForceRebuildLayoutImmediate(this.contentValue);
                this.viewBounds = new Bounds(this.viewRect.rect.center, this.viewRect.rect.size);
                this.contentBounds = GetBounds();
            }

            // Give back the space each expanding scrollbar takes from the viewport
            Vector2 viewSizeDelta = this.viewRect.sizeDelta;

            if (this.hSliderExpand && HScrollingNeeded())
            {
                viewSizeDelta.y = -(this.hSliderSize + this.horScrollbarSpacingValue);
            }

            if (this.vSliderExpand && VScrollingNeeded())
            {
                viewSizeDelta.x = -(this.vSliderSize + this.verScrollbarSpacingValue);
            }

            if (viewSizeDelta != this.viewRect.sizeDelta)
            {
                this.viewRect.sizeDelta = viewSizeDelta;
                this.viewBounds = new Bounds(this.viewRect.rect.center, this.viewRect.rect.size);
                this.contentBounds = GetBounds();
            }
        }

        public virtual void SetLayoutVertical()
        {
            UpdateScrollbarLayout();
            this.viewBounds = new Bounds(this.viewRect.rect.center, this.viewRect.rect.size);
            this.contentBounds = GetBounds();
        }

        private bool HScrollingNeeded() => !Application.isPlaying || this.contentBounds.size.x > this.viewBounds.size.x + 0.01f;

        private bool VScrollingNeeded() => !Application.isPlaying || this.contentBounds.size.y > this.viewBounds.size.y + 0.01f;


        private void UpdateCachedData()
        {
            Transform t = this.transform;

            this.horizontalScrollbarRect = this.horizontalScrollbarValue != null
                                            ? (RectTransform)this.horizontalScrollbarValue.transform
                                            : null;
            this.verticalScrollbarRect = this.verticalScrollbarValue != null
                                            ? (RectTransform)this.verticalScrollbarValue.transform
                                            : null;

            bool viewIsChild = this.viewRect.parent == t;
            bool hIsChild = this.horizontalScrollbarRect == null || this.horizontalScrollbarRect.parent == t;
            bool vIsChild = this.verticalScrollbarRect == null || this.verticalScrollbarRect.parent == t;
            bool allChildren = viewIsChild && hIsChild && vIsChild;

            bool horAutoHide = this.horScrollbarVisibilityValue == ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;
            bool verAutoHide = this.verScrollbarVisibilityValue == ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;
            this.hSliderExpand = allChildren && this.horizontalScrollbarRect != null && horAutoHide;
            this.vSliderExpand = allChildren && this.verticalScrollbarRect != null && verAutoHide;
            this.hSliderSize = this.horizontalScrollbarRect != null ? this.horizontalScrollbarRect.rect.height : 0f;
            this.vSliderSize = this.verticalScrollbarRect != null ? this.verticalScrollbarRect.rect.width : 0f;
        }

        private void UpdateScrollbarLayout()
        {
            if (this.hSliderExpand && this.horizontalScrollbarValue && this.horizontalScrollbarRect != null)
            {
                this.m_Tracker.Add(this, this.horizontalScrollbarRect,
                    DrivenTransformProperties.AnchorMinX | DrivenTransformProperties.AnchorMaxX |
                    DrivenTransformProperties.SizeDeltaX | DrivenTransformProperties.AnchoredPositionX);
                this.horizontalScrollbarRect.anchorMin = new Vector2(0, this.horizontalScrollbarRect.anchorMin.y);
                this.horizontalScrollbarRect.anchorMax = new Vector2(1, this.horizontalScrollbarRect.anchorMax.y);
                this.horizontalScrollbarRect.anchoredPosition = new Vector2(0, this.horizontalScrollbarRect.anchoredPosition.y);
                this.horizontalScrollbarRect.sizeDelta = HScrollingNeeded()
                    ? new Vector2(-(this.vSliderSize + this.horScrollbarSpacingValue), this.horizontalScrollbarRect.sizeDelta.y)
                    : new Vector2(0, this.horizontalScrollbarRect.sizeDelta.y);
            }

            if (this.vSliderExpand && this.verticalScrollbarValue && this.verticalScrollbarRect != null)
            {
                this.m_Tracker.Add(this, this.verticalScrollbarRect,
                    DrivenTransformProperties.AnchorMinY | DrivenTransformProperties.AnchorMaxY |
                    DrivenTransformProperties.SizeDeltaY | DrivenTransformProperties.AnchoredPositionY);
                this.verticalScrollbarRect.anchorMin = new Vector2(this.verticalScrollbarRect.anchorMin.x, 0);
                this.verticalScrollbarRect.anchorMax = new Vector2(this.verticalScrollbarRect.anchorMax.x, 1);
                this.verticalScrollbarRect.anchoredPosition = new Vector2(this.verticalScrollbarRect.anchoredPosition.x, 0);
                this.verticalScrollbarRect.sizeDelta = VScrollingNeeded()
                    ? new Vector2(this.verticalScrollbarRect.sizeDelta.x, -(this.hSliderSize + this.verScrollbarSpacingValue))
                    : new Vector2(this.verticalScrollbarRect.sizeDelta.x, 0);
            }
        }

        protected void SetDirty()
        {
            if (!IsActive()) 
                return;
            LayoutRebuilder.MarkLayoutForRebuild(this.rectTrans);
        }

        protected void SetDirtyCaching()
        {
            if (!IsActive()) 
                return;
            CanvasUpdateRegistry.RegisterCanvasElementForLayoutRebuild(this);
            LayoutRebuilder.MarkLayoutForRebuild(this.rectTrans);
            this.viewRectValue = null;
        }
        
        private void EnsureLayoutHasRebuilt()
        {
            if (!this.hasRebuiltLayout && !CanvasUpdateRegistry.IsRebuildingLayout())
                Canvas.ForceUpdateCanvases();
        }

        private static float RubberDelta(float overStretching, float viewSize)
                            => (1f - (1f / ((Mathf.Abs(overStretching) * 0.55f / viewSize) + 1f))) 
                               * viewSize * Mathf.Sign(overStretching);

        private bool ApproximatelyEqual(Bounds a, Bounds b)
                    => Vector3.SqrMagnitude(a.center - b.center) < POSITION_EPSILON
                       && Vector3.SqrMagnitude(a.extents - b.extents) < POSITION_EPSILON;
    }
}