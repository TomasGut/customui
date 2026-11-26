/*
 * CustomUI
 * ©Tomas Gut, 2025, All rights reserved.
 */

using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor.AnimatedValues;

using CustomUI.Components;

namespace CustomUIEditor.Components
{
    [CustomEditor(typeof(CustomGridView))]
    [CanEditMultipleObjects]
    public class CustomGridViewEditor : Editor
    {
        const string H_ERROR = "For this visibility mode, the Viewport property and the Horizontal Scrollbar property both needs to be set to a Rect Transform that is a child to the Scroll Rect.";
        const string V_ERROR = "For this visibility mode, the Viewport property and the Vertical Scrollbar property both needs to be set to a Rect Transform that is a child to the Scroll Rect.";
        
        private SerializedProperty viewportProperty;
        private SerializedProperty contentProperty;
        private SerializedProperty viewItemPrefabProperty;
        private SerializedProperty isSingleItemSelectionProperty;
        
        private SerializedProperty movementTypeProperty;
        private SerializedProperty elasticityProperty;
        private SerializedProperty inertiaProperty;
        private SerializedProperty decelerationRateProperty;
        private SerializedProperty scrollSensitivityProperty;
        private SerializedProperty itemsSpacingProperty;
        private SerializedProperty itemsPerRowProperty;
        private SerializedProperty gridOriginValueProperty;

        private SerializedProperty horizontalScrollbarProperty;
        private SerializedProperty verticalScrollbarProperty;
        private SerializedProperty horizontalScrollbarVisibilityProperty;
        private SerializedProperty verticalScrollbarVisibilityProperty;
        private SerializedProperty horizontalScrollbarSpacingProperty;
        private SerializedProperty verticalScrollbarSpacingProperty;
        
        private AnimBool bShowElasticity;
        private AnimBool bShowDecelerationRate;
        
        private bool viewportIsNotChild;
        private bool hScrollbarIsNotChild;
        private bool vScrollbarIsNotChild;
        /*
         */
        
        protected virtual void OnEnable()
        {
            viewportProperty = serializedObject.FindProperty("viewportValue");
            contentProperty = serializedObject.FindProperty("contentValue");
            viewItemPrefabProperty = serializedObject.FindProperty("itemPrefabValue");
            isSingleItemSelectionProperty = serializedObject.FindProperty("isSingleItemSelectionValue");
            
            movementTypeProperty = serializedObject.FindProperty("movementTypeValue");
            elasticityProperty = serializedObject.FindProperty("elasticityValue");
            inertiaProperty = serializedObject.FindProperty("hasInertiaValue");
            decelerationRateProperty = serializedObject.FindProperty("decelerationRateValue");
            scrollSensitivityProperty = serializedObject.FindProperty("scrollSensitivityValue");
            itemsSpacingProperty = serializedObject.FindProperty("itemSpacingValue");
            itemsPerRowProperty = serializedObject.FindProperty("itemsPerRow");
            gridOriginValueProperty = serializedObject.FindProperty("gridOriginValue");

            horizontalScrollbarProperty = serializedObject.FindProperty("horizontalScrollbarValue");
            verticalScrollbarProperty = serializedObject.FindProperty("verticalScrollbarValue");
            horizontalScrollbarVisibilityProperty = serializedObject.FindProperty("horScrollbarVisibilityValue");
            verticalScrollbarVisibilityProperty = serializedObject.FindProperty("verScrollbarVisibilityValue");
            horizontalScrollbarSpacingProperty = serializedObject.FindProperty("horScrollbarSpacingValue");
            verticalScrollbarSpacingProperty = serializedObject.FindProperty("verScrollbarSpacingValue");
            
            bShowElasticity = new AnimBool(Repaint);
            bShowDecelerationRate = new AnimBool(Repaint);
            SetAnimBools(true);
        }

        protected virtual void OnDisable()
        {
            bShowElasticity.valueChanged.RemoveListener(Repaint);
            bShowDecelerationRate.valueChanged.RemoveListener(Repaint);
        }

        void SetAnimBools(bool instant)
        {
            SetAnimBool(bShowElasticity, !movementTypeProperty.hasMultipleDifferentValues && movementTypeProperty.enumValueIndex == (int)ScrollRect.MovementType.Elastic, instant);
            SetAnimBool(bShowDecelerationRate, !inertiaProperty.hasMultipleDifferentValues && inertiaProperty.boolValue == true, instant);
        }

        void SetAnimBool(AnimBool a, bool value, bool instant)
        {
            if (instant)
                a.value = value;
            else
                a.target = value;
        }

        void CalculateCachedValues()
        {
            viewportIsNotChild = false;
            hScrollbarIsNotChild = false;
            vScrollbarIsNotChild = false;
            if (targets.Length == 1)
            {
                Transform transform = ((CustomGridView)target).transform;
                if (viewportProperty.objectReferenceValue == null || ((RectTransform)viewportProperty.objectReferenceValue).transform.parent != transform)
                    viewportIsNotChild = true;
                if (horizontalScrollbarProperty.objectReferenceValue == null || ((Scrollbar)horizontalScrollbarProperty.objectReferenceValue).transform.parent != transform)
                    hScrollbarIsNotChild = true;
                if (verticalScrollbarProperty.objectReferenceValue == null || ((Scrollbar)verticalScrollbarProperty.objectReferenceValue).transform.parent != transform)
                    vScrollbarIsNotChild = true;
            }
        }

        public override void OnInspectorGUI()
        {
            SetAnimBools(false);

            serializedObject.Update();
            // TODO: re-cache only on an actual change, once there is a reliable way to detect one
            CalculateCachedValues();

            CustomEditorUtils.HeaderLabel("Scroll view");

            EditorGUILayout.PropertyField(viewportProperty, EditorGUIUtility.TrTextContent("Viewport"));
            EditorGUILayout.PropertyField(contentProperty, EditorGUIUtility.TrTextContent("Content"));
            EditorGUILayout.PropertyField(viewItemPrefabProperty, EditorGUIUtility.TrTextContent("Item Prefab"));
            EditorGUILayout.PropertyField(isSingleItemSelectionProperty, EditorGUIUtility.TrTextContent("Is Single Item Selection"));

            EditorGUILayout.Space();

            EditorGUILayout.PropertyField(movementTypeProperty, EditorGUIUtility.TrTextContent("Movement Type"));
            if (EditorGUILayout.BeginFadeGroup(bShowElasticity.faded))
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(elasticityProperty, EditorGUIUtility.TrTextContent("Elasticity"));
                EditorGUI.indentLevel--;
            }

            EditorGUILayout.EndFadeGroup();

            EditorGUILayout.PropertyField(inertiaProperty, EditorGUIUtility.TrTextContent("Inertia"));
            if (EditorGUILayout.BeginFadeGroup(bShowDecelerationRate.faded))
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(decelerationRateProperty, EditorGUIUtility.TrTextContent("Deceleration Rate"));
                EditorGUI.indentLevel--;
            }

            EditorGUILayout.EndFadeGroup();

            EditorGUILayout.PropertyField(scrollSensitivityProperty, EditorGUIUtility.TrTextContent("Scroll Sensitivity"));

            EditorGUILayout.Space();
            
            EditorGUILayout.PropertyField(gridOriginValueProperty, EditorGUIUtility.TrTextContent("Grid origin"));
            EditorGUILayout.PropertyField(itemsPerRowProperty, EditorGUIUtility.TrTextContent("Items per row"));
            EditorGUILayout.PropertyField(itemsSpacingProperty, EditorGUIUtility.TrTextContent("Items spacing"));
            
            EditorGUILayout.Space();
            
            EditorGUILayout.PropertyField(horizontalScrollbarProperty);
            if (horizontalScrollbarProperty.objectReferenceValue && !horizontalScrollbarProperty.hasMultipleDifferentValues)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(horizontalScrollbarVisibilityProperty, EditorGUIUtility.TrTextContent("Visibility"));

                if ((ScrollRect.ScrollbarVisibility)horizontalScrollbarVisibilityProperty.enumValueIndex == ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport
                    && !horizontalScrollbarVisibilityProperty.hasMultipleDifferentValues)
                {
                    if (viewportIsNotChild || hScrollbarIsNotChild)
                        EditorGUILayout.HelpBox(H_ERROR, MessageType.Error);
                    EditorGUILayout.PropertyField(horizontalScrollbarSpacingProperty, EditorGUIUtility.TrTextContent("Spacing"));
                }

                EditorGUI.indentLevel--;
            }

            EditorGUILayout.PropertyField(verticalScrollbarProperty);
            if (verticalScrollbarProperty.objectReferenceValue && !verticalScrollbarProperty.hasMultipleDifferentValues)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(verticalScrollbarVisibilityProperty, EditorGUIUtility.TrTextContent("Visibility"));

                if ((ScrollRect.ScrollbarVisibility)verticalScrollbarVisibilityProperty.enumValueIndex == ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport
                    && !verticalScrollbarVisibilityProperty.hasMultipleDifferentValues)
                {
                    if (viewportIsNotChild || vScrollbarIsNotChild)
                        EditorGUILayout.HelpBox(V_ERROR, MessageType.Error);
                    EditorGUILayout.PropertyField(verticalScrollbarSpacingProperty, EditorGUIUtility.TrTextContent("Spacing"));
                }

                EditorGUI.indentLevel--;
            }
            
            serializedObject.ApplyModifiedProperties();
        }
    }
}
