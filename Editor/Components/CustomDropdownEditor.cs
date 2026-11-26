/*
 * Custom UI
 * ©Tomas Gut, 2025, All rights reserved.
 */

using UnityEditor;

using CustomUI.Components;
using CustomUIEditor.Core;

namespace CustomUIEditor.Components
{
    [CustomEditor(typeof(CustomDropdown))]
    [CanEditMultipleObjects]
    public class CustomDropdownEditor : CustomInteractableEditor
    {
        private SerializedProperty labelProperty;
        private SerializedProperty multiOptionsProperty;
        private SerializedProperty hasFixedContentProperty;
        private SerializedProperty itemPrefabProperty;
        private SerializedProperty dropdownViewportProperty;
        private SerializedProperty fixedContentProperty;
        private SerializedProperty scrollContentProperty;
        
        protected override void OnEnable()
        {
            base.OnEnable();
            
            labelProperty = serializedObject.FindProperty("labelBehaviour");
            multiOptionsProperty = serializedObject.FindProperty("multiOptions");
            hasFixedContentProperty = serializedObject.FindProperty("hasFixedContent");
            itemPrefabProperty = serializedObject.FindProperty("itemPrefab");
            dropdownViewportProperty = serializedObject.FindProperty("dropdownViewport");
            fixedContentProperty = serializedObject.FindProperty("fixedContent");
            scrollContentProperty = serializedObject.FindProperty("scrollContent");
            
            fieldsToExcludeFromAutoDisplay.Add("labelBehaviour");
            fieldsToExcludeFromAutoDisplay.Add("multiOptions");
            fieldsToExcludeFromAutoDisplay.Add("hasFixedContent");
            fieldsToExcludeFromAutoDisplay.Add("itemPrefab");
            fieldsToExcludeFromAutoDisplay.Add("dropdownViewport");
            fieldsToExcludeFromAutoDisplay.Add("fixedContent");
            fieldsToExcludeFromAutoDisplay.Add("scrollContent");
        }
        
        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();
            
            serializedObject.Update();
            
            EditorGUILayout.PropertyField(itemPrefabProperty);
            EditorGUILayout.PropertyField(dropdownViewportProperty);
            
            EditorGUILayout.Space();
            
            EditorGUILayout.PropertyField(hasFixedContentProperty);
            if (hasFixedContentProperty.boolValue)
            {
                EditorGUILayout.PropertyField(fixedContentProperty);
            }
            else
            {
                EditorGUILayout.PropertyField(scrollContentProperty);
            }
            
            EditorGUILayout.Space();

            EditorGUILayout.PropertyField(multiOptionsProperty);
            if (!multiOptionsProperty.boolValue)
            {
                EditorGUILayout.PropertyField(labelProperty);
            }
            
            serializedObject.ApplyModifiedProperties();
        }
    }
}
