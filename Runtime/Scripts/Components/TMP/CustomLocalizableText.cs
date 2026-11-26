/*
 * Custom UI
 * ©Tomas Gut, 2025, All rights reserved.
 */

using TMPro;
using UnityEngine;

#if UNITY_LOCALIZATION
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
#endif

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace CustomUI.Components
{
    [AddComponentMenu("Custom UI/Custom Localizable Text")]
    public class CustomLocalizableText : TextMeshProUGUI
    {
#if UNITY_LOCALIZATION
        [SerializeField] private LocalizedString stringReferenceValue = new LocalizedString();
        
        public LocalizedString stringReference => this.stringReferenceValue;

        private LocalizedString.ChangeHandler changeHandler;

        /// <summary>
        /// Shows a literal string. Drops the localized reference, otherwise the next
        /// refresh or re-enable would overwrite it.
        /// </summary>
        /// <param name="value">Raw text to display.</param>
        public new void SetText(string value)
        {
            ClearChangeHandler();

            this.stringReferenceValue = null;

            base.SetText(value);
        }

        /// <summary>
        /// Binds a <see cref="LocalizedString"/> and follows its change event, so the text
        /// tracks locale switches and refreshes.
        /// </summary>
        /// <param name="value">Reference to bind. May be <see langword="null"/>.</param>
        public void SetText(LocalizedString value)
        {
            ClearChangeHandler();

            this.stringReferenceValue = value;

            if (this.isActiveAndEnabled)
            {
                RegisterChangeHandler();
            }
            
            RefreshString();
        }

        /// <summary>
        /// Sets the table on the current <see cref="stringReference"/>, creating one if absent.
        /// Re-registers the handler, since an empty reference never had one.
        /// </summary>
        /// <param name="tableReference">Name or GUID of the string table.</param>
        public void SetTable(string tableReference)
        {
            if (this.stringReferenceValue == null)
            {
                this.stringReferenceValue = new LocalizedString();
            }

            ClearChangeHandler();

            this.stringReferenceValue.TableReference = tableReference;

            if (this.isActiveAndEnabled)
            {
                RegisterChangeHandler();
            }
        }

        /// <summary>
        /// Sets the entry on the current <see cref="stringReference"/>, creating one if absent.
        /// Re-registers the handler, since an empty reference never had one.
        /// </summary>
        /// <param name="entryName">Name or key of the entry inside the table.</param>
        public void SetEntry(string entryName)
        {
            if (this.stringReferenceValue == null)
            {
                this.stringReferenceValue = new LocalizedString();
            }

            ClearChangeHandler();

            this.stringReferenceValue.TableEntryReference = entryName;

            if (this.isActiveAndEnabled)
            {
                RegisterChangeHandler();
            }
        }

        /// <summary>
        /// Regenerates the localized string. Call after mutating
        /// <see cref="LocalizedString.Arguments"/> or any local variable the entry reads.
        /// </summary>
        public void RefreshString()
        {
            if (this.stringReferenceValue != null)
            {
                this.stringReferenceValue.RefreshString();
            }
        }

        protected override void OnEnable()
        {
            base.OnEnable();

            RegisterChangeHandler();

            RefreshString();
        }
        
        protected override void OnDisable()
        {
            base.OnDisable();

            ClearChangeHandler();
        }
        
        protected override void OnDestroy()
        {
            ClearChangeHandler();

            base.OnDestroy();
        }

#if UNITY_EDITOR
        protected override void OnValidate()
        {
            if (this.stringReferenceValue == null || this.stringReferenceValue.IsEmpty)
            {
                return;
            }

            Locale locale = LocalizationSettings.SelectedLocale;

            if (object.ReferenceEquals(locale, null))
            {
                locale = LocalizationSettings.ProjectLocale;
            }

            if (object.ReferenceEquals(locale, null))
            {
                return;
            }

            string value = LocalizationSettings.StringDatabase.GetLocalizedString(
                this.stringReferenceValue.TableReference,
                this.stringReferenceValue.TableEntryReference,
                locale);

            OnLocalizedStringChanged(value);

            base.OnValidate();
        }
#endif
        
        private void OnLocalizedStringChanged(string value)
        {
            base.SetText(value);

#if UNITY_EDITOR
            if (Application.isPlaying)
            {
                return;
            }

            SetAllDirty();
            EditorApplication.QueuePlayerLoopUpdate();
#endif
        }

        private void RegisterChangeHandler()
        {
            if (this.stringReferenceValue == null || this.stringReferenceValue.IsEmpty)
            {
                return;
            }

            if (this.changeHandler == null)
            {
                this.changeHandler = OnLocalizedStringChanged;
            }

            this.stringReferenceValue.StringChanged += this.changeHandler;
        }

        private void ClearChangeHandler()
        {
            if (this.stringReferenceValue == null || this.changeHandler == null)
            {
                return;
            }

            this.stringReferenceValue.StringChanged -= this.changeHandler;
        }
#endif
    }
}
