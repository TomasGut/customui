using System.Collections.Generic;
using System.Collections;
using System;

using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem;
#endif
using UnityEngine;

using CustomUI.Components;

namespace CustomUI.Core
{
#if ENABLE_LEGACY_INPUT_MANAGER
    [RequireComponent(typeof(StandaloneInputModule))]
#endif
    [RequireComponent(typeof(EventSystem))]
    [DisallowMultipleComponent]
    public class CustomEventSystem : MonoBehaviour
    {
        public static event Action<CustomInteractable> onNewInteractableFocused;
        public static event Action<bool> onBlockInputChanged;

        public static CustomEventSystem current
        {
            get
            {
                if (object.ReferenceEquals(innerInstance, null))
                    CreateInstance();
                return innerInstance;
            }
        }

        public bool blockInput
        {
            get => this.blockInputValue;
            set
            {
                if (this.blockInputValue == value)
                    return;

                this.blockInputValue = value;
                onBlockInputChanged?.Invoke(value);
            }
        }
        public CustomInteractable focused => this.currentFocused;

        [SerializeField] private float navigationsPerSecond = 10f;
        [SerializeField] private float holdThreshold = 0.4f;
        [SerializeField] private float rampUpDuration = 0.5f;

        private static CustomEventSystem innerInstance;

#if ENABLE_LEGACY_INPUT_MANAGER
        private string submitKey;
        private string cancelKey;
        private string navigateHorizontal;
        private string navigateVertical;
        
        private StandaloneInputModule standaloneInputModule;
#elif ENABLE_INPUT_SYSTEM
        private InputSystemUIInputModule uiModule;
        private Action<InputAction.CallbackContext> submitHandler;
        private Action<InputAction.CallbackContext> cancelHandler;
#endif

        private bool isHolding;
        private float holdStartTime;
        private float navigationAccumulator;
        private bool blockInputValue;
        private List<CustomInteractable> allInteractables = new List<CustomInteractable>();
        private CustomInteractable currentFocused;
        private EventSystem eventSystem;

        private void Awake()
        {
            this.eventSystem = EventSystem.current;
        }

        protected void Start()
        {
            CustomInteractable[] found = FindObjectsByType<CustomInteractable>(FindObjectsSortMode.None);
            for (int i = 0; i < found.Length; i++)
                RegisterInteractable(found[i]);

            if (this.eventSystem.firstSelectedGameObject == null)
                return;

            if (!this.eventSystem.firstSelectedGameObject.TryGetComponent<CustomInteractable>(out CustomInteractable first))
                return;

            SetFocus(first);
        }

        protected void OnEnable()
        {
#if ENABLE_INPUT_SYSTEM
            StartCoroutine(DelayedOnEnableRoutine());
#elif ENABLE_LEGACY_INPUT_MANAGER
            StandaloneInputModule standardModule = this.gameObject.GetComponent<StandaloneInputModule>();

            this.submitKey = standardModule.submitButton;
            this.cancelKey = standardModule.cancelButton;
            this.navigateVertical = standardModule.verticalAxis;
            this.navigateHorizontal = standardModule.horizontalAxis;
#endif
        }

#if ENABLE_INPUT_SYSTEM
        protected void OnDisable()
        {
            if (object.ReferenceEquals(this.uiModule, null))
                return;

            if (this.submitHandler != null)
                this.uiModule.submit.action.performed -= this.submitHandler;

            if (this.cancelHandler != null)
                this.uiModule.cancel.action.performed -= this.cancelHandler;

            this.submitHandler = null;
            this.cancelHandler = null;
            this.uiModule = null;
        }
#endif

        protected virtual void Update()
        {
            if (this.blockInput || object.ReferenceEquals(this.currentFocused, null))
                return;

#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetButtonUp(this.submitKey))
                Submit();

            if (Input.GetButtonUp(this.cancelKey))
                Cancel();

            Vector2 dir = Vector2.zero;

            dir.x = Input.GetAxisRaw(this.navigateHorizontal);
            dir.y = Input.GetAxisRaw(this.navigateVertical);
#elif ENABLE_INPUT_SYSTEM
            if (object.ReferenceEquals(this.uiModule, null))
                return;

            Vector2 dir = this.uiModule.move.action.ReadValue<Vector2>();
#endif

            if (dir == Vector2.zero)
            {
                this.isHolding = false;
                this.navigationAccumulator = 0f;
                return;
            }

            if (!this.isHolding)
            {
                this.isHolding = true;
                this.holdStartTime = Time.unscaledTime;
                this.navigationAccumulator = 0f;
                Navigate(dir);
                return;
            }

            float elapsedSinceHoldStart = Time.unscaledTime - this.holdStartTime;
            if (elapsedSinceHoldStart < this.holdThreshold)
                return;

            float elapsedSinceThresholdEnd = elapsedSinceHoldStart - this.holdThreshold;
            float t = this.rampUpDuration > 0f ? Mathf.Clamp01(elapsedSinceThresholdEnd / this.rampUpDuration) : 1f;
            float currentRate = Mathf.Lerp(0f, this.navigationsPerSecond, t);

            this.navigationAccumulator += Time.unscaledDeltaTime * currentRate;
            if (this.navigationAccumulator >= 1f)
            {
                this.navigationAccumulator -= 1f;
                Navigate(dir);
            }
        }

        // Resolved lazily rather than in Awake, so a system disabled during its own Awake is still findable later.
        private static void CreateInstance()
        {
            innerInstance = FindFirstObjectByType<CustomEventSystem>();
        }

        public void RegisterInteractable(CustomInteractable newInteractable)
        {
            if (this.allInteractables.Contains(newInteractable))
                return;

            this.allInteractables.Add(newInteractable);
        }

        public void UnregisterInteractable(CustomInteractable inInteractable)
        {
            if (!this.allInteractables.Contains(inInteractable))
                return;

            // TODO: get fallback direction interactable from inInteractable

            this.allInteractables.Remove(inInteractable);
            
            if (object.ReferenceEquals(this.currentFocused, inInteractable))
            {
                this.currentFocused = null;
            }
        }

        public void SetFocus(CustomInteractable newInteractable)
        {
            if (object.ReferenceEquals(newInteractable, null))
                return;

            if (object.ReferenceEquals(this.currentFocused, newInteractable))
                return;

            // Null event data marks these as navigation driven rather than pointer driven.
            if (!object.ReferenceEquals(this.currentFocused, null))
            {
                this.currentFocused.OnPointerExit(null);
            }

            this.currentFocused = newInteractable;

            this.currentFocused.OnPointerEnter(null);
            this.eventSystem.SetSelectedGameObject(newInteractable.gameObject);

            onNewInteractableFocused?.Invoke(this.currentFocused);
        }

        private void Navigate(Vector2 dir)
        {
            CustomInteractable next = this.currentFocused.GetNeighbor(dir, this.allInteractables);

            SetFocus(next);
        }

        private void Submit() => this.currentFocused.Submit();

        private void Cancel() => this.currentFocused.Cancel();

#if ENABLE_INPUT_SYSTEM
        private void InputCheck(Action eventCall)
        {
            if (this.blockInput || object.ReferenceEquals(this.currentFocused, null))
                return;
            
            eventCall();
        }
        
        // EventSystem.currentInputModule is only set once BaseInputModule.OnEnable has run UpdateModules(),
        // so binding waits a frame. Ordering between our OnEnable and the module's is not guaranteed.
        private IEnumerator DelayedOnEnableRoutine()
        {
            yield return null;

            this.uiModule = this.eventSystem.currentInputModule as InputSystemUIInputModule;

            if (object.ReferenceEquals(this.uiModule, null))
                yield break;

            this.submitHandler = (InputAction.CallbackContext context) => InputCheck(this.Submit);
            this.cancelHandler = (InputAction.CallbackContext context) => InputCheck(this.Cancel);

            this.uiModule.submit.action.performed += this.submitHandler;
            this.uiModule.cancel.action.performed += this.cancelHandler;
        }
#endif
    }
}
