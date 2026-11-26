/*
 * CustomUI
 * ©Tomas Gut, 2025
 * Rewritten code from Unity ScrollRect
 */

using System;

using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine;

using CustomUI.Core;

namespace CustomUI.Components
{
    /// <summary>
    /// Scrolling, dragging and scrollbar handling, rewritten from Unity's ScrollRect for a single axis.
    /// Does no clipping of its own, pair the viewport with a Mask for that.
    /// </summary>
    public partial class CustomScrollView : UIBehaviour, IInitializePotentialDragHandler, IBeginDragHandler, IEndDragHandler,
                                            IDragHandler, IScrollHandler, ICanvasElement, ILayoutElement, ILayoutGroup
    {
        private const int VISIBLE_ITEMS_BUFFER = 1;
        private const float POSITION_EPSILON = 0.0001f;
        private const float DEFAULT_ITEM_SIZE = 50f;

        [SerializeField] private RectTransform viewportValue;
        [SerializeField] private RectTransform contentValue;
        [SerializeField] private bool isSingleItemSelectionValue;

        [SerializeField] private ScrollRect.MovementType movementTypeValue = ScrollRect.MovementType.Clamped;
        [SerializeField] private float elasticityValue = 0.1f;
        [SerializeField] private bool hasInertiaValue = true;
        [SerializeField] private float decelerationRateValue = 0.135f; // Only used when inertia is enabled
        [SerializeField] private float scrollSensitivityValue = 1.0f;

        [SerializeField] private Scrollbar scrollbarValue;
        [SerializeField] private ScrollRect.ScrollbarVisibility scrollbarVisibilityValue;
        [SerializeField] private float scrollbarSpacingValue;

        /// <summary>
        /// The rect that moves when scrolling. Must be a child of the viewport.
        /// </summary>
        public RectTransform content
        {
            get => this.contentValue;
            set => this.contentValue = value;
        }

        /// <summary>
        /// The one axis this view scrolls along. There is no free scrolling, use the grid view for that.
        /// </summary>
        public AxisType axis
        {
            get => this.axisTypeValue;
            set => this.axisTypeValue = value;
        }

        /// <summary>
        /// Scroll position along the active axis, 0 at the left or bottom edge and 1 at the far end.
        /// </summary>
        public float normalizedPosition
        {
            get => GetNormalizedPosition();
            set => SetNormalizedPosition(value, (int)this.axisTypeValue);
        }

        /// <summary>
        /// What happens at the ends: Unrestricted, Elastic bounce-back, or hard Clamped.
        /// </summary>
        public ScrollRect.MovementType movementType
        {
            get => this.movementTypeValue;
            set => this.movementTypeValue = value;
        }

        /// <summary>
        /// How far past the end the content gives before springing back. Elastic movement only.
        /// </summary>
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
        /// Speed left after one second, so 0.5 halves it. Defaults to 0.135, ignored unless inertia is on.
        /// </summary>
        public float decelerationRate
        {
            get => this.decelerationRateValue;
            set => this.decelerationRateValue = value;
        }

        /// <summary>
        /// Multiplier on wheel and trackpad deltas. Higher scrolls further per notch.
        /// </summary>
        public float scrollSensitivity
        {
            get => this.scrollSensitivityValue;
            set => this.scrollSensitivityValue = value;
        }

        /// <summary>
        /// Current content velocity, in units per second.
        /// </summary>
        public Vector2 velocity
        {
            get => this.velocityValue;
            set => this.velocityValue = value;
        }

        /// <summary>
        /// The window the content is seen through, and the content's parent.
        /// </summary>
        public RectTransform viewport
        {
            get => this.viewportValue;
            set
            {
                this.viewportValue = value;
                SetDirtyCaching();
            }
        }

        /// <summary>
        /// Optional scrollbar for the active axis. Assigning one rewires its value listener.
        /// </summary>
        public Scrollbar scrollbar
        {
            get => this.scrollbarValue;
            set
            {
                if (this.scrollbarValue)
                {
                    this.scrollbarValue.onValueChanged.RemoveListener(SetNormalizedPosition);
                }
                this.scrollbarValue = value;
                if (this.scrollbarValue)
                {
                    this.scrollbarValue.onValueChanged.AddListener(SetNormalizedPosition);
                }
                SetDirtyCaching();
            }
        }

        /// <summary>
        /// When the scrollbar shows, and whether hiding it hands its space back to the viewport.
        /// </summary>
        public ScrollRect.ScrollbarVisibility scrollbarVisibility
        {
            get => this.scrollbarVisibilityValue;
            set
            {
                this.scrollbarVisibilityValue = value;
                SetDirtyCaching();
            }
        }

        /// <summary>
        /// Gap left between the scrollbar and the viewport it shrinks.
        /// </summary>
        public float scrollbarSpacing
        {
            get => this.scrollbarSpacingValue;
            set
            {
                this.scrollbarSpacingValue = value;
                SetDirty();
            }
        }

        public bool isSingleItemSelection
        {
            get => this.isSingleItemSelectionValue;
            set => this.isSingleItemSelectionValue = value;
        }

        // ILayoutElement sizing. -1 everywhere means this view states no size of its own and
        // lets whatever parent layout is in charge decide. Override in a derived class to opt in.

        public virtual float minWidth => -1;
        public virtual float maxWidth => LayoutUtility.DefaultMaxSize;
        public virtual float preferredWidth => -1;
        public virtual float flexibleWidth => -1;
        public virtual float minHeight => -1;
        public virtual float maxHeight => LayoutUtility.DefaultMaxSize;
        public virtual float preferredHeight => -1;
        public virtual float flexibleHeight => -1;
        public virtual int layoutPriority => -1;

        /// <summary>
        /// Raised on every scroll position change, with the normalised position along the active axis.
        /// A plain delegate, not a UnityEvent, so it can only be subscribed from code.
        /// </summary>
        public Action<float> onValueChanged;

        // Where the drag started, in local space, and where the content sat at that moment
        private Vector2 pointerStartLocalCursor;
        private Vector2 contentStartPosition;

        private RectTransform viewRectValue;

        protected RectTransform viewRect
        {
            get
            {
                if (object.ReferenceEquals(this.viewRectValue, null))
                {
                    this.viewRectValue = !object.ReferenceEquals(this.viewportValue, null)
                                            ? this.viewportValue
                                            : (RectTransform)transform;
                }
                return this.viewRectValue;
            }
        }

        private Bounds contentBounds;
        private Bounds viewBounds;

        private Vector2 velocityValue;

        private bool isDragging;
        private bool isScrolling;

        private Vector2 prevPosition;
        private Bounds prevContentBounds;
        private Bounds prevViewBounds;
        [NonSerialized] private bool hasRebuiltLayout;

        private bool sliderExpand;
        private float sliderSize;

        [NonSerialized] private RectTransform rectTransValue;

        private bool scrollingNeeded
        {
            get
            {
                if (Application.isPlaying)
                {
                    return this.axisTypeValue == AxisType.Horizontal
                        ? this.contentBounds.size.x > this.viewBounds.size.x + 0.01f
                        : this.contentBounds.size.y > this.viewBounds.size.y + 0.01f;
                }
                return true;
            }
        }

        private RectTransform rectTransform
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

        // Only ever touched through its own methods, so the compiler sees no assignment
#pragma warning disable 649
        private DrivenRectTransformTracker m_Tracker;
#pragma warning restore 649

#if UNITY_EDITOR
        protected override void OnValidate()
        {
            SetDirtyCaching();
        }
#endif

        protected override void OnEnable()
        {
            base.OnEnable();

            if (this.scrollbarValue)
            {
                this.scrollbarValue.onValueChanged.AddListener(SetNormalizedPosition);
            }

            CanvasUpdateRegistry.RegisterCanvasElementForLayoutRebuild(this);
            SetDirty();
        }

        protected override void OnDisable()
        {
            CanvasUpdateRegistry.UnRegisterCanvasElementForRebuild(this);

            if (this.scrollbarValue)
            {
                this.scrollbarValue.onValueChanged.RemoveListener(SetNormalizedPosition);
            }

            this.isDragging = false;
            this.isScrolling = false;
            this.hasRebuiltLayout = false;
            this.m_Tracker.Clear();
            this.velocityValue = Vector2.zero;
            LayoutRebuilder.MarkLayoutForRebuild(this.rectTransform);
            base.OnDisable();
        }

        protected virtual void LateUpdate()
        {
            if (!this.contentValue)
                return;

            EnsureLayoutHasRebuilt();
            UpdateBounds();
            float deltaTime = Time.unscaledDeltaTime;
            Vector2 offset = CalculateOffset(Vector2.zero);

            // A zero or negative deltaTime would divide by zero in the velocity maths below
            if (deltaTime > 0.0f)
            {
                if (!this.isDragging && (offset != Vector2.zero || this.velocityValue != Vector2.zero))
                {
                    Vector2 position = this.contentValue.anchoredPosition;
                    for (int axis = 0; axis < 2; axis++)
                    {
                        // Past the end and elastic, so spring back
                        if (this.movementTypeValue == ScrollRect.MovementType.Elastic && offset[axis] != 0)
                        {
                            float speed = this.velocityValue[axis];
                            float smoothTime = this.elasticityValue;
                            if (this.isScrolling)
                            {
                                smoothTime *= 3.0f;
                            }
                            position[axis] = Mathf.SmoothDamp(this.contentValue.anchoredPosition[axis],
                                                            this.contentValue.anchoredPosition[axis] + offset[axis],
                                                            ref speed, smoothTime,
                                                            Mathf.Infinity, deltaTime);
                            if (Mathf.Abs(speed) < 1)
                            {
                                speed = 0;
                            }
                            this.velocityValue[axis] = speed;
                        }
                        // In bounds, so just coast and decay
                        else if (this.hasInertiaValue)
                        {
                            this.velocityValue[axis] *= Mathf.Pow(this.decelerationRateValue, deltaTime);
                            if (Mathf.Abs(this.velocityValue[axis]) < 1)
                            {
                                this.velocityValue[axis] = 0;
                            }
                            position[axis] += this.velocityValue[axis] * deltaTime;
                        }
                        // Neither spring nor inertia, so nothing should be moving on its own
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
                    this.velocityValue = Vector3.Lerp(this.velocityValue, newVelocity, deltaTime * 10);
                }
            }

            bool positionChanged = (this.contentValue.anchoredPosition - this.prevPosition).sqrMagnitude > POSITION_EPSILON;
            bool viewChanged = !ApproximatelyEqual(this.viewBounds, this.prevViewBounds);
            bool contentChanged = !ApproximatelyEqual(this.contentBounds, this.prevContentBounds);

            if (viewChanged || contentChanged || positionChanged)
            {
                UpdateScrollbars(offset);
                UISystemProfilerApi.AddMarker("ScrollRect.value", this);
                this.onValueChanged?.Invoke(this.normalizedPosition);
                RefreshActiveFromContent();
                UpdatePrevData();
            }

            UpdateScrollbarVisibility();
            this.isScrolling = false;
        }

        /// <summary>
        /// Refreshes cached data before layout and bounds after it.
        /// </summary>
        /// <param name="executing">Which CanvasUpdate step is running.</param>
        public virtual void Rebuild(CanvasUpdate executing)
        {
            if (executing == CanvasUpdate.Prelayout)
            {
                UpdateCachedData();
            }

            if (executing == CanvasUpdate.PostLayout)
            {
                UpdateBounds();
                UpdateScrollbars(Vector2.zero);
                UpdatePrevData();

                this.hasRebuiltLayout = true;
            }
        }

        public virtual void LayoutComplete()
        {
        }

        public virtual void GraphicUpdateComplete()
        {
        }

        /// <summary>
        /// Active only with a content rect assigned, since everything here drives that rect.
        /// </summary>
        public override bool IsActive()
        {
            return base.IsActive() && !object.ReferenceEquals(this.contentValue, null);
        }

        /// <summary>
        /// Zeroes the velocity, stopping any inertia mid-coast.
        /// </summary>
        public virtual void StopMovement()
        {
            this.velocityValue = Vector2.zero;
        }

        public virtual void OnScroll(PointerEventData data)
        {
            if (!IsActive())
                return;

            EnsureLayoutHasRebuilt();
            UpdateBounds();

            Vector2 delta = data.scrollDelta;
            delta.y *= -1;
            switch (this.axisTypeValue)
            {
                case AxisType.Vertical:
                    if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
                    {
                        delta.y = delta.x;
                    }
                    delta.x = 0;
                    break;
                case AxisType.Horizontal:
                    if (Mathf.Abs(delta.y) > Mathf.Abs(delta.x))
                    {
                        delta.x = -delta.y;
                    }
                    delta.y = 0;
                    break;
            }

            if (data.IsScrolling())
            {
                this.isScrolling = true;
            }

            Vector2 position = this.contentValue.anchoredPosition;
            position += delta * this.scrollSensitivityValue;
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

        /// <summary>
        /// Records the grab point the whole drag is measured against.
        /// </summary>
        public virtual void OnBeginDrag(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left)
                return;

            if (!IsActive())
                return;

            UpdateBounds();

            this.pointerStartLocalCursor = Vector2.zero;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(this.viewRect, eventData.position,
                                                    eventData.pressEventCamera, out this.pointerStartLocalCursor);
            this.contentStartPosition = this.contentValue.anchoredPosition;
            this.isDragging = true;
        }

        /// <summary>
        /// Releases the drag. Whatever velocity built up carries on as inertia.
        /// </summary>
        public virtual void OnEndDrag(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left)
                return;

            this.isDragging = false;
        }

        /// <summary>
        /// Moves the content by the drag delta, rubber-banding it past the ends when elastic.
        /// </summary>
        public virtual void OnDrag(PointerEventData eventData)
        {
            if (!this.isDragging)
                return;

            if (eventData.button != PointerEventData.InputButton.Left)
                return;

            if (!IsActive())
                return;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(this.viewRect, eventData.position,
                                                        eventData.pressEventCamera, out Vector2 localCursor))
            {
                return;
            }

            UpdateBounds();

            Vector2 pointerDelta = localCursor - this.pointerStartLocalCursor;
            Vector2 position = this.contentStartPosition + pointerDelta;

            // How far this position sits outside the bounds, zero while in range
            Vector2 offset = CalculateOffset(position - this.contentValue.anchoredPosition);
            position += offset;
            if (this.movementTypeValue == ScrollRect.MovementType.Elastic)
            {
                if (offset.x != 0)
                {
                    position.x = position.x - RubberDelta(offset.x, this.viewBounds.size.x);
                }

                if (offset.y != 0)
                {
                    position.y = position.y - RubberDelta(offset.y, this.viewBounds.size.y);
                }
            }

            SetContentAnchoredPosition(position);
        }

        /// <summary>
        /// Moves the content, pinning the off-axis coordinate so only the scroll axis can shift.
        /// </summary>
        protected virtual void SetContentAnchoredPosition(Vector2 position)
        {
            switch (this.axisTypeValue)
            {
                case AxisType.Vertical:
                    position.x = this.contentValue.anchoredPosition.x;
                    break;
                case AxisType.Horizontal:
                    position.y = this.contentValue.anchoredPosition.y;
                    break;
            }

            if (position != this.contentValue.anchoredPosition)
            {
                this.contentValue.anchoredPosition = position;
                UpdateBounds();
            }
        }

        /// <summary>
        /// Snapshots the current position and bounds. Call before changing them, the next frame
        /// compares against this to decide whether anything actually moved.
        /// </summary>
        protected void UpdatePrevData()
        {
            if (object.ReferenceEquals(this.contentValue, null))
            {
                this.prevPosition = Vector2.zero;
            }
            else
            {
                this.prevPosition = this.contentValue.anchoredPosition;
            }
            this.prevViewBounds = this.viewBounds;
            this.prevContentBounds = this.contentBounds;
        }

        private void EnsureLayoutHasRebuilt()
        {
            if (!this.hasRebuiltLayout && !CanvasUpdateRegistry.IsRebuildingLayout())
            {
                Canvas.ForceUpdateCanvases();
            }
        }

        private void UpdateCachedData()
        {
            Transform transform = this.transform;
            this.scrollbarRect = !object.ReferenceEquals(this.scrollbarValue, null)
                                ? (RectTransform)this.scrollbarValue.transform : null;

            // A missing element counts as a child, so an absent scrollbar does not block expansion
            bool viewIsChild = (this.viewRect.parent == transform);
            bool scrollbarIsChild = (!this.scrollbarRect || this.scrollbarRect.parent == transform);
            bool allAreChildren = (viewIsChild && scrollbarIsChild);

            this.sliderExpand = allAreChildren && this.scrollbarRect &&
                              this.scrollbarVisibility == ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;

            if (object.ReferenceEquals(this.scrollbarRect, null))
            {
                this.sliderSize = 0f;
            }
            else
            {
                this.sliderSize = this.axisTypeValue == AxisType.Vertical ? this.scrollbarRect.rect.width : this.scrollbarRect.rect.height;
            }
        }

        private void UpdateScrollbars(Vector2 offset)
        {
            if (!this.scrollbarValue)
                return;

            switch (this.axisTypeValue)
            {
                case AxisType.Vertical:
                    if (this.contentBounds.size.y > 0)
                    {
                        this.scrollbarValue.size = Mathf.Clamp01((this.viewBounds.size.y - Mathf.Abs(offset.y)) / this.contentBounds.size.y);
                    }
                    else
                    {
                        this.scrollbarValue.size = 1;
                    }
                    this.scrollbarValue.value = this.normalizedPosition;
                    break;
                case AxisType.Horizontal:
                    if (this.contentBounds.size.x > 0)
                    {
                        this.scrollbarValue.size = Mathf.Clamp01((this.viewBounds.size.x - Mathf.Abs(offset.x)) / this.contentBounds.size.x);
                    }
                    else
                    {
                        this.scrollbarValue.size = 1;
                    }
                    this.scrollbarValue.value = this.normalizedPosition;
                    break;
            }
        }

        private float GetNormalizedPosition()
        {
            if (this.axisTypeValue == AxisType.Horizontal)
            {
                UpdateBounds();
                if ((this.contentBounds.size.x <= this.viewBounds.size.x) || Mathf.Approximately(this.contentBounds.size.x, this.viewBounds.size.x))
                    return (this.viewBounds.min.x > this.contentBounds.min.x) ? 1 : 0;

                return (this.viewBounds.min.x - this.contentBounds.min.x) / (this.contentBounds.size.x - this.viewBounds.size.x);
            }
            else
            {
                UpdateBounds();
                if ((this.contentBounds.size.y <= this.viewBounds.size.y) || Mathf.Approximately(this.contentBounds.size.y, this.viewBounds.size.y))
                    return (this.viewBounds.min.y > this.contentBounds.min.y) ? 1 : 0;

                return (this.viewBounds.min.y - this.contentBounds.min.y) / (this.contentBounds.size.y - this.viewBounds.size.y);
            }
        }

        protected virtual void SetNormalizedPosition(float normalizedPosition)
                            => SetNormalizedPosition(normalizedPosition, (int)this.axisTypeValue);

        /// <summary>
        /// Jumps the content to a normalised position, killing velocity on that axis.
        /// </summary>
        /// <param name="value">Position from 0 at the left or bottom edge to 1 at the far end.</param>
        /// <param name="axis">0 for horizontal, 1 for vertical.</param>
        protected virtual void SetNormalizedPosition(float value, int axis)
        {
            EnsureLayoutHasRebuilt();
            UpdateBounds();

            SetNormalizedAdditionalPos(value, axis);

            // Scrollable range is whatever the content has beyond the view
            float hiddenLength = this.contentBounds.size[axis] - this.viewBounds.size[axis];
            // Where the content's near edge should land, in view space
            float contentBoundsMinPosition = this.viewBounds.min[axis] - value * hiddenLength;
            // Same target expressed as an anchored position
            float newAnchoredPosition = this.contentValue.anchoredPosition[axis] + contentBoundsMinPosition -
                                        this.contentBounds.min[axis];

            Vector3 anchoredPosition = this.contentValue.anchoredPosition;
            if (Mathf.Abs(anchoredPosition[axis] - newAnchoredPosition) > 0.01f)
            {
                anchoredPosition[axis] = newAnchoredPosition;
                this.contentValue.anchoredPosition = anchoredPosition;
                this.velocityValue[axis] = 0;
                UpdateBounds();
            }
        }

        /// <summary>
        /// Hook that runs mid-way through SetNormalizedPosition, after its bounds update.
        /// Overriding SetNormalizedPosition itself would run before or after both bounds updates,
        /// which is too early or too late for anything that depends on them.
        /// </summary>
        /// <param name="value">Position from 0 at the left or bottom edge to 1 at the far end.</param>
        /// <param name="axis">0 for horizontal, 1 for vertical.</param>
        protected virtual void SetNormalizedAdditionalPos(float value, int axis) {}

        private static float RubberDelta(float overStretching, float viewSize)
        {
            return (1 - (1 / ((Mathf.Abs(overStretching) * 0.55f / viewSize) + 1))) * viewSize *
                   Mathf.Sign(overStretching);
        }

        protected override void OnRectTransformDimensionsChange()
        {
            SetDirty();
        }

        // Nothing to measure, the sizing properties above already report no opinion
        public virtual void CalculateLayoutInputHorizontal()
        {
        }

        public virtual void CalculateLayoutInputVertical()
        {
        }

        /// <summary>
        /// Sizes the viewport around the scrollbar. Runs in the horizontal pass for both axes,
        /// because the fit test needs the viewport settled before SetLayoutVertical places the bar.
        /// </summary>
        public virtual void SetLayoutHorizontal()
        {
            this.m_Tracker.Clear();
            UpdateCachedData();

            if (this.sliderExpand)
            {
                this.m_Tracker.Add(this, this.viewRect,
                    DrivenTransformProperties.Anchors |
                    DrivenTransformProperties.SizeDelta |
                    DrivenTransformProperties.AnchoredPosition);

                // Start from a full size viewport, to test whether the content fits without a bar
                this.viewRect.anchorMin = Vector2.zero;
                this.viewRect.anchorMax = Vector2.one;
                this.viewRect.sizeDelta = Vector2.zero;
                this.viewRect.anchoredPosition = Vector2.zero;

                // Immediate rebuild, the bounds below have to reflect the size just set
                LayoutRebuilder.ForceRebuildLayoutImmediate(this.content);
                this.viewBounds = new Bounds(this.viewRect.rect.center, this.viewRect.rect.size);
                this.contentBounds = GetBounds();
            }

            // It did not fit, so take the bar's width back out of the viewport
            if (this.sliderExpand && this.scrollingNeeded)
            {
                this.viewRect.sizeDelta = this.axisTypeValue == AxisType.Vertical
                                    ? new Vector2(-(this.sliderSize + this.scrollbarSpacingValue), this.viewRect.sizeDelta.y)
                                    : new Vector2(this.viewRect.sizeDelta.x, -(this.sliderSize + this.scrollbarSpacingValue));
                this.viewBounds = new Bounds(this.viewRect.rect.center, this.viewRect.rect.size);
                this.contentBounds = GetBounds();
            }
        }

        /// <summary>
        /// Places the scrollbar itself, once SetLayoutHorizontal has settled the viewport.
        /// </summary>
        public virtual void SetLayoutVertical()
        {
            UpdateScrollbarLayout();
            this.viewBounds = new Bounds(this.viewRect.rect.center, this.viewRect.rect.size);
            this.contentBounds = GetBounds();
        }

        public void UpdateScrollbarVisibility() => UpdateOneScrollbarVisibility(this.scrollingNeeded, this.scrollbarVisibilityValue, this.scrollbarValue);

        private static void UpdateOneScrollbarVisibility(bool xScrollingNeeded,
                            ScrollRect.ScrollbarVisibility scrollbarVisibility, Scrollbar scrollbar)
        {
            if (scrollbar)
            {
                if (scrollbarVisibility == ScrollRect.ScrollbarVisibility.Permanent)
                {
                    scrollbar.gameObject.SetActive(true);
                }
                else
                {
                    if (scrollbar.gameObject.activeSelf != xScrollingNeeded)
                        scrollbar.gameObject.SetActive(xScrollingNeeded);
                }
            }
        }

        private void UpdateScrollbarLayout()
        {
            if (this.sliderExpand && this.scrollbarValue)
            {

                switch (this.axisTypeValue)
                {
                    case AxisType.Horizontal:
                        this.m_Tracker.Add(this, this.scrollbarRect,
                            DrivenTransformProperties.AnchorMinX |
                            DrivenTransformProperties.AnchorMaxX |
                            DrivenTransformProperties.SizeDeltaX |
                            DrivenTransformProperties.AnchoredPositionX);
                        this.scrollbarRect.anchorMin = new Vector2(0, this.scrollbarRect.anchorMin.y);
                        this.scrollbarRect.anchorMax = new Vector2(1, this.scrollbarRect.anchorMax.y);
                        this.scrollbarRect.anchoredPosition = new Vector2(0, this.scrollbarRect.anchoredPosition.y);
                        // Nothing claims the corner on a single-axis view, so the bar runs full length
                        this.scrollbarRect.sizeDelta = new Vector2(0, this.scrollbarRect.sizeDelta.y);
                        break;

                    case AxisType.Vertical:
                        this.m_Tracker.Add(this, this.scrollbarRect,
                            DrivenTransformProperties.AnchorMinY |
                            DrivenTransformProperties.AnchorMaxY |
                            DrivenTransformProperties.SizeDeltaY |
                            DrivenTransformProperties.AnchoredPositionY);
                        this.scrollbarRect.anchorMin = new Vector2(this.scrollbarRect.anchorMin.x, 0);
                        this.scrollbarRect.anchorMax = new Vector2(this.scrollbarRect.anchorMax.x, 1);
                        this.scrollbarRect.anchoredPosition = new Vector2(this.scrollbarRect.anchoredPosition.x, 0);
                        // Nothing claims the corner on a single-axis view, so the bar runs full length
                        this.scrollbarRect.sizeDelta = new Vector2(this.scrollbarRect.sizeDelta.x, 0);
                        break;
                }
            }
        }

        /// <summary>
        /// Recomputes the view and content bounds every position change measures against.
        /// </summary>
        protected void UpdateBounds()
        {
            this.viewBounds = new Bounds(this.viewRect.rect.center, this.viewRect.rect.size);
            this.contentBounds = GetBounds();

            if (object.ReferenceEquals(this.contentValue, null))
                return;

            Vector3 contentSize = this.contentBounds.size;
            Vector3 contentPos = this.contentBounds.center;
            Vector2 contentPivot = this.contentValue.pivot;
            AdjustBounds(ref this.viewBounds, ref contentPivot, ref contentSize, ref contentPos);
            this.contentBounds.size = contentSize;
            this.contentBounds.center = contentPos;

            if (this.movementType == ScrollRect.MovementType.Clamped)
            {
                // Content that has just shrunk can leave a gap at either end. Pull it back so no
                // edge sits inside the view. Safe because AdjustBounds above already padded the
                // content out to at least view size.
                Vector2 delta = Vector2.zero;
                if (this.viewBounds.max.x > this.contentBounds.max.x)
                {
                    delta.x = Math.Min(this.viewBounds.min.x - this.contentBounds.min.x,
                        this.viewBounds.max.x - this.contentBounds.max.x);
                }
                else if (this.viewBounds.min.x < this.contentBounds.min.x)
                {
                    delta.x = Math.Max(this.viewBounds.min.x - this.contentBounds.min.x,
                        this.viewBounds.max.x - this.contentBounds.max.x);
                }

                if (this.viewBounds.min.y < this.contentBounds.min.y)
                {
                    delta.y = Math.Max(this.viewBounds.min.y - this.contentBounds.min.y,
                        this.viewBounds.max.y - this.contentBounds.max.y);
                }
                else if (this.viewBounds.max.y > this.contentBounds.max.y)
                {
                    delta.y = Math.Min(this.viewBounds.min.y - this.contentBounds.min.y,
                        this.viewBounds.max.y - this.contentBounds.max.y);
                }

                if (delta.sqrMagnitude > float.Epsilon)
                {
                    contentPos = this.contentValue.anchoredPosition + delta;
                    switch (this.axisTypeValue)
                    {
                        case AxisType.Horizontal:
                            contentPos.x = this.contentValue.anchoredPosition.x;
                            break;
                        case AxisType.Vertical:
                            contentPos.y = this.contentValue.anchoredPosition.y;
                            break;
                    }
                    AdjustBounds(ref this.viewBounds, ref contentPivot, ref contentSize, ref contentPos);
                }
            }
        }

        internal static void AdjustBounds(ref Bounds viewBounds, ref Vector2 contentPivot, ref Vector3 contentSize,
                                            ref Vector3 contentPos)
        {
            // Pads the content bounds out to at least view size, which is what makes content
            // smaller than the view unscrollable rather than free-floating. The padding grows away
            // from the content's pivot, so a top pivot expands downwards. Plays well with
            // ContentSizeFitter too.
            Vector3 excess = viewBounds.size - contentSize;
            if (excess.x > 0)
            {
                contentPos.x -= excess.x * (contentPivot.x - 0.5f);
                contentSize.x = viewBounds.size.x;
            }

            if (excess.y > 0)
            {
                contentPos.y -= excess.y * (contentPivot.y - 0.5f);
                contentSize.y = viewBounds.size.y;
            }
        }

        private readonly Vector3[] corners = new Vector3[4];

        private Bounds GetBounds()
        {
            if (object.ReferenceEquals(this.contentValue, null))
                return new Bounds();

            this.contentValue.GetWorldCorners(this.corners);
            Matrix4x4 viewWorldToLocalMatrix = this.viewRect.worldToLocalMatrix;
            return InternalGetBounds(this.corners, ref viewWorldToLocalMatrix);
        }

        internal static Bounds InternalGetBounds(Vector3[] corners, ref Matrix4x4 viewWorldToLocalMatrix)
        {
            Vector3 vMin = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            Vector3 vMax = new Vector3(float.MinValue, float.MinValue, float.MinValue);

            for (int j = 0; j < 4; j++)
            {
                Vector3 v = viewWorldToLocalMatrix.MultiplyPoint3x4(corners[j]);
                vMin = Vector3.Min(v, vMin);
                vMax = Vector3.Max(v, vMax);
            }

            Bounds bounds = new Bounds(vMin, Vector3.zero);
            bounds.Encapsulate(vMax);
            return bounds;
        }

        private Vector2 CalculateOffset(Vector2 delta)
        {
            return InternalCalculateOffset(ref this.viewBounds, ref this.contentBounds,
                this.axisTypeValue == AxisType.Horizontal, this.axisTypeValue == AxisType.Vertical,
                this.movementTypeValue, ref delta);
        }

        internal static Vector2 InternalCalculateOffset(ref Bounds viewBounds, ref Bounds contentBounds,
            bool horizontal, bool vertical, ScrollRect.MovementType movementType, ref Vector2 delta)
        {
            Vector2 offset = Vector2.zero;
            if (movementType == ScrollRect.MovementType.Unrestricted)
                return offset;

            Vector2 min = contentBounds.min;
            Vector2 max = contentBounds.max;

            // Held in locals so a near-zero offset can be snapped to 0, otherwise float noise
            // would rebuild the layout every frame (case 1010178)

            if (horizontal)
            {
                min.x += delta.x;
                max.x += delta.x;

                float maxOffset = viewBounds.max.x - max.x;
                float minOffset = viewBounds.min.x - min.x;

                if (minOffset < -0.001f)
                    offset.x = minOffset;
                else if (maxOffset > 0.001f)
                    offset.x = maxOffset;
            }

            if (vertical)
            {
                min.y += delta.y;
                max.y += delta.y;

                float maxOffset = viewBounds.max.y - max.y;
                float minOffset = viewBounds.min.y - min.y;

                if (maxOffset > 0.001f)
                    offset.y = maxOffset;
                else if (minOffset < -0.001f)
                    offset.y = minOffset;
            }

            return offset;
        }

        /// <summary>
        /// Queues a layout rebuild, for changes that only move things around.
        /// </summary>
        protected void SetDirty()
        {
            if (!IsActive())
                return;

            LayoutRebuilder.MarkLayoutForRebuild(this.rectTransform);
        }

        /// <summary>
        /// Same, plus it drops the cached viewRect. For changes that swap the rects themselves.
        /// </summary>
        protected void SetDirtyCaching()
        {
            if (!IsActive())
                return;

            CanvasUpdateRegistry.RegisterCanvasElementForLayoutRebuild(this);
            LayoutRebuilder.MarkLayoutForRebuild(this.rectTransform);

            this.viewRectValue = null;
        }

        private bool ApproximatelyEqual(Bounds a, Bounds b)
        {
            return Vector3.SqrMagnitude(a.center - b.center) < POSITION_EPSILON
                   && Vector3.SqrMagnitude(a.extents - b.extents) < POSITION_EPSILON;
        }
    }
}
