/*
 * Custom UI
 * ©Tomas Gut, 2025, All rights reserved.
 */

#if UNITY_LOCALIZATION
using UnityEditor;
using UnityEngine;

using TMPro.EditorUtilities;

using CustomUI.Components;

namespace CustomUIEditor.Components
{
    [CustomEditor(typeof(CustomLocalizableText))]
    [CanEditMultipleObjects]
    public class CustomLocalizableTextEditor : TMP_EditorPanelUI
    {
        private const string StringReferencePropertyName = "stringReferenceValue";
        private const string SectionHeaderLabel = "<b>Localized String</b>";

        private SerializedProperty stringReferenceProperty;

        protected override void OnEnable()
        {
            base.OnEnable();

            this.stringReferenceProperty = serializedObject.FindProperty(StringReferencePropertyName);
        }

        public override void OnInspectorGUI()
        {
            if (IsMixSelectionTypes())
            {
                return;
            }

            serializedObject.Update();

            CustomEditorUtils.HeaderLabel("Localized String");
            DrawStringReference();

            CustomEditorUtils.HeaderLabel("Main settings");
            DrawMainSettings();

            CustomEditorUtils.HeaderLabel("Extra settings");
            DrawMargins();
            DrawGeometrySorting();
            DrawIsTextObjectScaleStatic();
            DrawRaycastTarget();
            DrawRichText();
            DrawMaskable();
            DrawParsing();
            DrawEmojiFallbackSupport();
            DrawSpriteAsset();
            DrawStyleSheet();
            DrawFontFeatures();
            DrawPadding();

            EditorGUILayout.Space();

            if (serializedObject.ApplyModifiedProperties() || m_HavePropertiesChanged)
            {
                m_TextComponent.havePropertiesChanged = true;
                m_HavePropertiesChanged = false;
            }
        }

        private void DrawStringReference()
        {
            EditorGUILayout.Space();
            
            EditorGUILayout.PropertyField(this.stringReferenceProperty);
        }
    }
}
#endif
