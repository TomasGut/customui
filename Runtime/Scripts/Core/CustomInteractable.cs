/*
 * Custom UI
 * ©Tomas Gut, 2025, All rights reserved.
 */

using System.Collections.Generic;
using System.Collections;
using System;

using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

using CustomUI.Data;
using CustomUI.Styles;
using CustomUI.Attributes;

namespace CustomUI.Core
{
    [Serializable]
    public struct CustomInteractableTargetsStyles
    {
        [SerializeField] public Graphic[] targetedGraphic;
        [SerializeField] public BasicColorStyle style;
    }

    /// <summary>
    /// Visual states an Interactable moves between.
    /// </summary>
    public enum CustomInteractionState
    {
        /// <summary>
        /// Idle, nothing is touching it.
        /// </summary>
        Normal,

        /// <summary>
        /// Under the pointer, or holding navigation focus.
        /// </summary>
        [InspectorName("Highlighted/Focused")] Focused,

        /// <summary>
        /// Held down, until the pointer is released.
        /// </summary>
        Pressed,

        /// <summary>
        /// Toggled on and staying that way.
        /// </summary>
        Selected,

        /// <summary>
        /// Still reachable and clickable, but the click is routed elsewhere.
        /// </summary>
        Locked,

        /// <summary>
        /// Out of play, neither focusable nor clickable.
        /// </summary>
        Disabled,
    }

    /// <summary>
    /// How an Interactable shows its state changes.
    /// </summary>
    public enum CustomTransition
    {
        /// <summary>
        /// Nothing visual happens.
        /// </summary>
        None,

        /// <summary>
        /// Tints the targeted graphics from the color block.
        /// </summary>
        ColorTint,

        /// <summary>
        /// Animates a shader float per state on the material targets.
        /// </summary>
        Material,

        /// <summary>
        /// Fires a trigger on the Animator for each state.
        /// </summary>
        Animation
    }

    [RequireComponent(typeof(RectTransform))]
    [AddComponentMenu("Custom UI/Custom Interactable")]
	public class CustomInteractable : UIBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler
    {
        private const int CUSTOM_INTERACTION_STATE_COUNT = 6;
        
        [SerializeField] private bool interactableValue = true;
        [SerializeField] private bool isNavigableValue = true;
        [SerializeField] private bool upNavEnabled = true;
        [SerializeField] private bool downNavEnabled = true;
        [SerializeField] private bool leftNavEnabled = true;
        [SerializeField] private bool rightNavEnabled = true;
        [SerializeField] private CustomInteractable upInteractable;
        [SerializeField] private CustomInteractable downInteractable;
        [SerializeField] private CustomInteractable leftInteractable;
        [SerializeField] private CustomInteractable rightInteractable;
        [SerializeField] private Vector2 fallbackDirection;
        
        [SerializeField] private bool highlightOverSelected = false;
        [SerializeField] private CustomTransition transitionValue = CustomTransition.ColorTint;
        [SerializeField, InlineList("style")] private CustomInteractableTargetsStyles[] targetedGraphicsStyles = Array.Empty<CustomInteractableTargetsStyles>();
        [SerializeField] private Graphic[] materialTargetsValue;
        [SerializeField] private CustomTriggersBlock transitionTriggersBlockValue = new CustomTriggersBlock();
        
        /// <summary>
        /// How state changes are shown. Setting it reapplies the current state immediately.
        /// </summary>
        public CustomTransition transition
        {
            get { return this.transitionValue; }
            set
            {
                if (EqualityComparer<CustomTransition>.Default.Equals(this.transitionValue, value))
                    return;
                
                this.transitionValue = value;
                OnSetProperty();
            }
        }

        /// <summary>
        /// Per-state names and timing. Animation reads the names as Animator triggers,
        /// Material reads them as shader properties and uses the duration and curve.
        /// Under any other transition mode nothing here has an effect.
        /// </summary>
        public CustomTriggersBlock transitionTriggersBlock
        {
            get => this.transitionTriggersBlockValue;
            set
            {
                if (value.Equals(this.transitionTriggersBlockValue))
                    return;
                
                this.transitionTriggersBlockValue = value;
                RefreshStateTriggerCaches();
                OnSetProperty();
            }
        }

        public RectTransform rectTransform => (RectTransform)this.transform;

        public event Action<bool, CustomInteractable> onFocusedChanged;
        public event Action<bool, CustomInteractable> onSelectedChanged;
        public event Action onSubmitted;
        public event Action onCancelled;

        /// <summary>
        /// The raw flag on this component. Use IsInteractable() to also honour parent CanvasGroups.
        /// </summary>
        public bool interactable => this.interactableValue;

        public bool isSelected => this.hasSelection;

        public bool isNavigable
        {
            get => this.isNavigableValue;
            set => this.isNavigableValue = value;
        }
        
        protected CustomInteractionState currentCustomInteractionState
        {
            get
            {
                if (!IsInteractable())
                    return CustomInteractionState.Disabled;
                if (this.isPointerDown)
                    return CustomInteractionState.Pressed;
                if (this.isHighlighted && this.highlightOverSelected)
                    return CustomInteractionState.Focused;
                if (this.hasSelection)
                    return CustomInteractionState.Selected;
                if (this.isHighlighted)
                    return CustomInteractionState.Focused;
                return CustomInteractionState.Normal;
            }
        }

        private bool enableCalled;
        private bool groupsAllowInteraction = true;

        private bool isHighlighted;
        private bool isPointerDown;
        private bool hasSelection;
        
        private Coroutine currentMaterialTransition;
        // Live shader float per state. Interrupting a transition reads from here, so no state is
        // ever orphaned partway to a value it never reaches.
        private readonly float[] currentMaterialStateValues = new float[CUSTOM_INTERACTION_STATE_COUNT];
        // Snapshot buffer AnimateMaterialValue reuses, so a transition allocates nothing.
        private readonly float[] materialStartValues = new float[CUSTOM_INTERACTION_STATE_COUNT];
        // Cached Shader.PropertyToID per state. -1 marks an empty name, skipped when applying.
        private readonly int[] materialStatePropertyIds = new int[CUSTOM_INTERACTION_STATE_COUNT];
        // Cached Animator.StringToHash per state. -1 marks an empty name, skipped when firing.
        private readonly int[] animatorStateHashes = new int[CUSTOM_INTERACTION_STATE_COUNT];
        // Last trigger fired, -1 when none. Only one trigger is ever pending, so resetting this one
        // before the next SetTrigger is enough.
        private int lastAnimatorTriggerHash = -1;
        private readonly List<CanvasGroup> canvasGroupCache = new List<CanvasGroup>();

        protected CustomInteractable() { }
        
        /// <summary>
        /// Animator on this GameObject. Fetched per access, so cache it in hot paths.
        /// </summary>
        public Animator animator
        {
            get => GetComponent<Animator>();
        }

        protected override void Awake()
        {
            /*
            if (m_TargetGraphic == null)
                m_TargetGraphic = GetComponent<Graphic>();
            */

            // Start fully in Normal, so a fade that runs before any instant transition has somewhere to fade from.
            this.currentMaterialStateValues[(int)CustomInteractionState.Normal] = 1f;
            RefreshStateTriggerCaches();
        }
        
        protected override void OnCanvasGroupChanged()
        {
            bool parentGroupAllowsInteraction = ParentGroupAllowsInteraction();

            if (parentGroupAllowsInteraction != this.groupsAllowInteraction)
            {
                this.groupsAllowInteraction = parentGroupAllowsInteraction;
                OnSetProperty();
            }
        }

        public bool ParentGroupAllowsInteraction()
        {
            Transform t = this.transform;
            while (t != null)
            {
                t.GetComponents(this.canvasGroupCache);
                for (int i = 0; i < this.canvasGroupCache.Count; i++)
                {
                    if (this.canvasGroupCache[i].enabled && !this.canvasGroupCache[i].interactable)
                        return false;

                    if (this.canvasGroupCache[i].ignoreParentGroups)
                        return true;
                }

                t = t.parent;
            }

            return true;
        }

        /// <summary>
        /// True only when this is interactable and no parent CanvasGroup blocks it.
        /// </summary>
        public virtual bool IsInteractable()
        {
            return this.groupsAllowInteraction && this.interactableValue;
        }

        public virtual void SetInteractable(bool newIsInteractable)
        {
            if (this.interactableValue == newIsInteractable)
                return;
            
            this.interactableValue = newIsInteractable;
                
            if (!this.interactableValue && EventSystem.current != null && EventSystem.current.currentSelectedGameObject == this.gameObject)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }

            OnSetProperty();
        }

        // Unity calls this when an animation drives our serialized properties
        protected override void OnDidApplyAnimationProperties()
        {
            OnSetProperty();
        }

        // Registers with the event system and restores the visual state
        protected override void OnEnable()
        {
            // enableCalled guards against Unity raising OnEnable twice for one interactable
            if (this.enableCalled)
                return;

            base.OnEnable();

            if (EventSystem.current && EventSystem.current.currentSelectedGameObject == this.gameObject)
            {
                this.isHighlighted = true;
            }

            this.isPointerDown = false;
            this.groupsAllowInteraction = ParentGroupAllowsInteraction();
            DoStateTransition(this.currentCustomInteractionState, true);

            this.enableCalled = true;
            
            if (!this.isNavigable)
                return;

            CustomEventSystem customSystem = CustomEventSystem.current;
            
            if (object.ReferenceEquals(customSystem, null))
                return;
            
            customSystem.RegisterInteractable(this);
        }

        protected override void OnTransformParentChanged()
        {
            base.OnTransformParentChanged();

            // A new parent may put us under a different CanvasGroup, so re-evaluate
            OnCanvasGroupChanged();
        }

        private void OnSetProperty()
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
                DoStateTransition(this.currentCustomInteractionState, true);
            else
#endif
                DoStateTransition(this.currentCustomInteractionState, false);
        }

        // Unregisters from the event system and drops any in-flight transition
        protected override void OnDisable()
        {
            // Mirrors the OnEnable guard, only tear down what was actually set up
            if (!this.enableCalled)
                return;

            InstantClearState();
            base.OnDisable();

            this.enableCalled = false;

            CustomEventSystem customSystem = CustomEventSystem.current;
            
            if (object.ReferenceEquals(customSystem, null))
                return;
            
            customSystem.UnregisterInteractable(this);
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            
            CustomEventSystem customSystem = CustomEventSystem.current;
            
            if (object.ReferenceEquals(customSystem, null))
                return;
            
            customSystem.UnregisterInteractable(this);
        }

        public void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus && IsPressed())
            {
                InstantClearState();
            }
        }

#if UNITY_EDITOR
        protected override void OnValidate()
        {
            base.OnValidate();
            //m_Colors.fadeDuration = Mathf.Max(m_Colors.fadeDuration, 0.0f);

            // OnValidate can land before OnEnable, when the Animator and Graphics we touch below
            // may not exist yet, so everything here is gated on being active. (case 618186)
            if (this.isActiveAndEnabled)
            {
                if (!this.interactable && EventSystem.current != null && EventSystem.current.currentSelectedGameObject == this.gameObject)
                    EventSystem.current.SetSelectedGameObject(null);

                // Trigger names may have just been edited, so the cached ids and hashes are stale
                RefreshStateTriggerCaches();

                // The transition mode may have changed too, and the old one is unknown, so wipe
                // every transition's visuals before reapplying the current state.
                foreach (CustomInteractableTargetsStyles item in this.targetedGraphicsStyles)
                {
                    foreach (Graphic graphic in item.targetedGraphic)
                    {
                        StartColorTween(graphic, Color.white, true);
                    }
                }
                // Animator triggers are per-object rather than per-graphic, so one reset covers it
                TriggerAnimation(CustomInteractionState.Normal);


                DoStateTransition(this.currentCustomInteractionState, true);
            }
        }

        protected override void Reset() { }

#endif // if UNITY_EDITOR
        
        /* Interaction functions */
        
        /// <summary>
        /// Marks the pointer as held and re-evaluates the state. Left button only.
        /// </summary>
        public virtual void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left)
                return;

            /*
            // Selection tracking
            if (IsInteractable() && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(this.gameObject, eventData);
             */

            this.isPointerDown = true;
            EvaluateAndTransitionToInteractionState();
        }

        /// <summary>
        /// Releases the hold and re-evaluates the state. Left button only.
        /// </summary>
        public virtual void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left)
                return;

            this.isPointerDown = false;
            EvaluateAndTransitionToInteractionState();
        }

        /// <summary>
        /// Doubles as the focus entry point, hover and navigation focus are the same thing here.
        /// The event system passes null event data when it arrives through navigation.
        /// </summary>
        public virtual void OnPointerEnter(PointerEventData eventData)
        {
            if (this.isHighlighted)
                return;
            
            this.isHighlighted = true;
            EvaluateAndTransitionToInteractionState();
            
            if (!this.interactableValue)
                return;

            // A scene may have no CustomEventSystem. OnFocusSet below still runs either way,
            // so listeners stay in sync without one.
            CustomEventSystem customSystem = CustomEventSystem.current;
            if (!object.ReferenceEquals(customSystem, null))
            {
                customSystem.SetFocus(this);
            }

            OnFocusSet(true);
        }

        /// <summary>
        /// Doubles as the defocus entry point, the mirror of OnPointerEnter.
        /// </summary>
        public virtual void OnPointerExit(PointerEventData eventData)
        {
            this.isHighlighted = false;
            EvaluateAndTransitionToInteractionState();

            // Read through a local, currentSelectedGameObject on a null EventSystem would throw
            EventSystem eventSystem = EventSystem.current;
            if (!this.interactableValue && (object.ReferenceEquals(eventSystem, null) || !object.ReferenceEquals(eventSystem.currentSelectedGameObject, this.gameObject)))
                return;

            OnFocusSet(false);
        }

        public virtual void SetSelected(bool selected)
        {
            if (this.hasSelection == selected)
                return;

            this.hasSelection = selected;
            this.onSelectedChanged?.Invoke(selected, this);

            EvaluateAndTransitionToInteractionState();
        }
        
        /// <summary>
        /// Raised by CustomEventSystem on submit input. Override to act on it, and call base.
        /// </summary>
        public virtual void Submit()
        {
            this.onSubmitted?.Invoke();
        }

        /// <summary>
        /// Raised by CustomEventSystem on cancel input. Override to act on it, and call base.
        /// </summary>
        public virtual void Cancel()
        {
            this.onCancelled?.Invoke();
        }

        /* Navigation functions */

        public CustomInteractable GetNeighbor(Vector2 direction, List<CustomInteractable> allElements)
        {
            if (RedirectNavigationToChild(direction))
                return null;
            
            if (!this.isNavigable)
                return null;
            
            if (direction == Vector2.up)
            {
                if (!this.upNavEnabled)
                    return null;
                if (!object.ReferenceEquals(this.upInteractable, null))
                    return this.upInteractable;
            }
            else if (direction == Vector2.down)
            {
                if (!this.downNavEnabled)
                    return null;
                if (!object.ReferenceEquals(this.downInteractable, null))
                    return this.downInteractable;
            }
            else if (direction == Vector2.left)
            {
                if (!this.leftNavEnabled)
                    return null;
                if (!object.ReferenceEquals(this.leftInteractable, null))
                    return this.leftInteractable;
            }
            else if (direction == Vector2.right)
            {
                if (!this.rightNavEnabled)
                    return null;
                if (!object.ReferenceEquals(this.rightInteractable, null))
                    return this.rightInteractable;
            }

            // No neighbour wired up for this direction, so fall back to picking one by position
            return FindBestCandidate(direction, allElements);
        }

        public CustomInteractable GetPredefinedInteractable(Vector2 direction)
        {
            if (direction == Vector2.up)
                return this.upInteractable;
            else if (direction == Vector2.down)
                return this.downInteractable;
            else if (direction == Vector2.left)
                return this.leftInteractable;
            else if (direction == Vector2.right)
                return this.rightInteractable;

            return null;
        }
        
        public void SetPredefinedInteractable(Vector2 direction, CustomInteractable newInteractable)
        {
            if (direction == Vector2.up)
                this.upInteractable = newInteractable;
            else if (direction == Vector2.down)
                this.downInteractable = newInteractable;
            else if (direction == Vector2.left)
                this.leftInteractable = newInteractable;
            else if (direction == Vector2.right)
                this.rightInteractable = newInteractable;
        }
        
        /// <summary>
        /// Swaps the style on one targeted graphics group. Takes effect on the next transition.
        /// </summary>
        /// <param name="targetIndex">Which group to restyle.</param>
        /// <param name="newStyle">Style to apply.</param>
        /// <returns>False when the index is out of range, so nothing changed.</returns>
        public bool OverrideStyle(int targetIndex, BasicColorStyle newStyle)
        {
            if (targetIndex < 0 || targetIndex >= this.targetedGraphicsStyles.Length)
                return false;

            this.targetedGraphicsStyles[targetIndex].style = newStyle;
            return true;
        }
        
        /// <summary>
        /// Drops the hover and press flags, so a re-enable does not resume mid-interaction.
        /// </summary>
        protected virtual void InstantClearState()
        {
            //string triggerName = animationTriggersValue.normalTrigger;

            this.isHighlighted = false;
            this.isPointerDown = false;
        }

        protected virtual void OnFocusSet(bool focused)
        {
            this.onFocusedChanged?.Invoke(focused, this);
        }

        /// <summary>
        /// Drives the visuals for a state, through whichever transition mode is configured.
        /// </summary>
        /// <param name="state">State to move to.</param>
        /// <param name="instant">True snaps, skipping the fade.</param>
        protected virtual void DoStateTransition(CustomInteractionState state, bool instant)
        {
            if (!this.gameObject.activeInHierarchy)
                return;

            switch (this.transitionValue)
            {
                case CustomTransition.None:
                    break;
                case CustomTransition.ColorTint:
                    DoColorTintTransition(state, instant);
                    break;
                case CustomTransition.Material:
                    DoMaterialTransition(state, instant);
                    break;
                case CustomTransition.Animation:
                    DoAnimationTransition(state, instant);
                    break;
            }
        }

        private void DoColorTintTransition(CustomInteractionState state, bool instant)
        {
            foreach (CustomInteractableTargetsStyles item in this.targetedGraphicsStyles)
            {
                if (item.style == null)
                    return;

                Color tintColor = state switch
                {
                    CustomInteractionState.Normal => item.style.colors.normalColor,
                    CustomInteractionState.Focused => item.style.colors.highlightedColor,
                    CustomInteractionState.Pressed => item.style.colors.pressedColor,
                    CustomInteractionState.Selected => item.style.colors.selectedColor,
                    CustomInteractionState.Locked => item.style.colors.lockedColor,
                    CustomInteractionState.Disabled => item.style.colors.disabledColor,
                    _ => Color.black,
                };

                foreach (Graphic graphic in item.targetedGraphic)
                {
                    StartColorTween(graphic, tintColor * item.style.colors.colorMultiplier, instant, item.style.colors.fadeDuration);
                }
            }
        }

        private void DoMaterialTransition(CustomInteractionState state, bool instant)
        {
            // Cut off any in-flight fade. currentMaterialStateValues already holds where the
            // visuals actually are, so the next coroutine picks up from there.
            if (this.currentMaterialTransition != null)
            {
                StopCoroutine(this.currentMaterialTransition);
                this.currentMaterialTransition = null;
            }

            // With no targets the coroutine would set nothing, so do not pay for it
            if (this.materialTargetsValue == null || this.materialTargetsValue.Length == 0)
                return;

            if (instant)
            {
                for (int i = 0; i < CUSTOM_INTERACTION_STATE_COUNT; i++)
                    this.currentMaterialStateValues[i] = (i == (int)state) ? 1f : 0f;

                ApplyMaterialStateValues();
            }
            else
            {
                this.currentMaterialTransition = StartCoroutine(AnimateMaterialValue(state, this.transitionTriggersBlockValue.duration, this.transitionTriggersBlockValue.transitionCurve));
            }
        }

        private void DoAnimationTransition(CustomInteractionState state, bool instant) => TriggerAnimation(state);

        private void StartColorTween(Graphic graphic, Color targetColor, bool instant, float duration = 0.1f)
        {
            if (graphic == null)
                return;

            graphic.CrossFadeColor(targetColor, instant ? 0f : duration, true, true);
        }

        private IEnumerator AnimateMaterialValue(CustomInteractionState state, float duration, AnimationCurve curve)
        {
            // Every state fades from wherever it currently sits, not from 0, so chained
            // interruptions stay continuous. Into the reused buffer, to allocate nothing.
            for (int i = 0; i < CUSTOM_INTERACTION_STATE_COUNT; i++)
            {
                this.materialStartValues[i] = this.currentMaterialStateValues[i];
            }

            int targetIndex = (int)state;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                float progress = elapsed / duration;
                // Ease the linear progress, or leave it linear when no curve is set
                float t = (curve != null && curve.length > 0) ? curve.Evaluate(progress) : progress;

                for (int i = 0; i < CUSTOM_INTERACTION_STATE_COUNT; i++)
                {
                    float endValue = (i == targetIndex) ? 1f : 0f;
                    this.currentMaterialStateValues[i] = Mathf.Lerp(this.materialStartValues[i], endValue, t);
                }

                ApplyMaterialStateValues();

                elapsed += Time.deltaTime;
                yield return null;
            }

            // Snap to the exact endpoints, otherwise repeated interruptions accumulate float drift
            for (int i = 0; i < CUSTOM_INTERACTION_STATE_COUNT; i++)
            {
                this.currentMaterialStateValues[i] = (i == targetIndex) ? 1f : 0f;
            }

            ApplyMaterialStateValues();
        }

        private void ApplyMaterialStateValues()
        {
            foreach (Graphic target in this.materialTargetsValue)
            {
                if (object.ReferenceEquals(target, null))
                    continue;

                Material material = target.materialForRendering;
                for (int i = 0; i < CUSTOM_INTERACTION_STATE_COUNT; i++)
                {
                    int propertyId = this.materialStatePropertyIds[i];
                    // -1 is an unnamed slot, nothing to set
                    if (propertyId == -1)
                        continue;
                    material.SetFloat(propertyId, this.currentMaterialStateValues[i]);
                }
            }
        }

        // Rebuilds both id caches from the current trigger names. Run whenever those names can
        // have changed: Awake, inspector edits, and reassigning transitionTriggersBlock.
        private void RefreshStateTriggerCaches()
        {
            for (int i = 0; i < CUSTOM_INTERACTION_STATE_COUNT; i++)
            {
                string stateName = GetStateTriggerName((CustomInteractionState)i);
                // An empty name becomes -1 in both caches, which both apply paths skip
                bool isEmpty = string.IsNullOrEmpty(stateName);
                this.materialStatePropertyIds[i] = isEmpty ? -1 : Shader.PropertyToID(stateName);
                this.animatorStateHashes[i] = isEmpty ? -1 : Animator.StringToHash(stateName);
            }
        }
        
        private string GetStateTriggerName(CustomInteractionState state)
        {
            return state switch
            {
                CustomInteractionState.Normal => this.transitionTriggersBlockValue.normal,
                CustomInteractionState.Focused => this.transitionTriggersBlockValue.highlighted,
                CustomInteractionState.Pressed => this.transitionTriggersBlockValue.pressed,
                CustomInteractionState.Selected => this.transitionTriggersBlockValue.selected,
                CustomInteractionState.Locked => this.transitionTriggersBlockValue.locked,
                CustomInteractionState.Disabled => this.transitionTriggersBlockValue.disabled,
                _ => string.Empty,
            };
        }
        
        private void TriggerAnimation(CustomInteractionState state)
        {
            if (this.transitionValue != CustomTransition.Animation)
                return;

            // This state has no trigger name, nothing to fire
            int triggerHash = this.animatorStateHashes[(int)state];
            if (triggerHash == -1)
                return;

            // The animator property runs GetComponent on every access, so resolve it once here
            Animator anim = this.animator;
            if (anim == null || !anim.isActiveAndEnabled || !anim.hasBoundPlayables)
                return;

            // We only ever fire one trigger at a time, so resetting the last one covers it
            if (this.lastAnimatorTriggerHash != -1)
            {
                anim.ResetTrigger(this.lastAnimatorTriggerHash);
            }

            anim.SetTrigger(triggerHash);
            this.lastAnimatorTriggerHash = triggerHash;
        }

        /// <summary>
        /// True while hovered or focused, but not while pressed or selected - those states win.
        /// </summary>
        protected bool IsHighlighted()
        {
            if (!IsActive() || !IsInteractable())
                return false;
            return this.isHighlighted && !this.isPointerDown && !this.hasSelection;
        }

        /// <summary>
        /// True while the pointer is held down on an active, interactable element.
        /// </summary>
        private bool IsPressed()
        {
            if (!IsActive() || !IsInteractable())
                return false;
            return this.isPointerDown;
        }

        // Re-derives the state from the current flags and animates into it
        private void EvaluateAndTransitionToInteractionState()
        {
            if (!IsActive() || !IsInteractable())
                return;

            DoStateTransition(this.currentCustomInteractionState, false);
        }

        /// <summary>
        /// Override to consume a navigation input internally, as a slider or selector does.
        /// </summary>
        /// <returns>True when handled, which stops focus from moving to a neighbour.</returns>
        protected virtual bool RedirectNavigationToChild(Vector2 direction)
        {
            return false;
        }

        private CustomInteractable FindBestCandidate(Vector2 dir, List<CustomInteractable> allElements)
        {
            Vector2 from = this.rectTransform.position;

            CustomInteractable best = null;
            float bestScore = Mathf.Infinity;

            for (int i = 0; i < allElements.Count; i++)
            {
                CustomInteractable candidate = allElements[i];

                if (object.ReferenceEquals(candidate, this))
                    continue;
                if (!candidate.isNavigable)
                    continue;
                if (!IsInDirection(from, candidate.rectTransform.position, dir))
                    continue;

                float score = ComputeScore(from, candidate.rectTransform.position, dir);
                if (score < bestScore)
                {
                    bestScore = score;
                    best = candidate;
                }
            }

            return best;
        }

        private bool IsInDirection(Vector2 from, Vector2 to, Vector2 dir)
        {
            Vector2 delta = to - from;
            return Vector2.Dot(delta.normalized, dir) > 0.5f; // Must be somewhat aligned
        }

        private float ComputeScore(Vector2 from, Vector2 to, Vector2 dir)
        {
            Vector2 delta = to - from;
            float dx = Mathf.Abs(delta.x);
            float dy = Mathf.Abs(delta.y);

            if (dir == Vector2.right || dir == Vector2.left)
                return dx + dy * 2f; // bias against vertical offset
            else
                return dy + dx * 2f; // bias against horizontal offset
        }
    }
}
