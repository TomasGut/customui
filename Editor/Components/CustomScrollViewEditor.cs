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
    [CustomEditor(typeof(CustomScrollView))]
    [CanEditMultipleObjects]
    public class CustomScrollViewEditor : Editor
    {
        const string ERROR = "For this visibility mode, the Viewport property and the Vertical Scrollbar property both needs to be set to a Rect Transform that is a child to the Scroll Rect.";
        
        private SerializedProperty viewportProperty;
        private SerializedProperty contentProperty;
        private SerializedProperty viewItemPrefabProperty;
        private SerializedProperty isSingleItemSelectionProperty;
        
        private SerializedProperty movementTypeProperty;
        private SerializedProperty elasticityProperty;
        private SerializedProperty inertiaProperty;
        private SerializedProperty decelerationRateProperty;
        private SerializedProperty scrollSensitivityProperty;
        
        private SerializedProperty axisProperty;
        private SerializedProperty itemsSpacingProperty;
        private SerializedProperty scrollbarProperty;
        private SerializedProperty scrollbarVisibilityProperty;
        private SerializedProperty scrollbarSpacingProperty;
        
        /*
        private SerializedProperty isHorizontalProperty;
        private SerializedProperty isVerticalProperty;
        private SerializedProperty horizontalScrollbarProperty;
        private SerializedProperty verticalScrollbarProperty;
        private SerializedProperty horizontalScrollbarVisibilityProperty;
        private SerializedProperty verticalScrollbarVisibilityProperty;
        private SerializedProperty horizontalScrollbarSpacingProperty;
        private SerializedProperty verticalScrollbarSpacingProperty;
         */
        
        private AnimBool bShowElasticity;
        private AnimBool bShowDecelerationRate;
        
        private bool viewportIsNotChild;
        private bool scrollbarIsNotChild;
        /*
        private bool hScrollbarIsNotChild;
        private bool vScrollbarIsNotChild;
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
            
            axisProperty = serializedObject.FindProperty("axisTypeValue");
            itemsSpacingProperty = serializedObject.FindProperty("itemsSpacing");
            scrollbarProperty = serializedObject.FindProperty("scrollbarValue");
            scrollbarVisibilityProperty = serializedObject.FindProperty("scrollbarVisibilityValue");
            scrollbarSpacingProperty = serializedObject.FindProperty("scrollbarSpacingValue");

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
            scrollbarIsNotChild = false;
            if (targets.Length == 1)
            {
                Transform transform = ((CustomScrollView)target).transform;
                if (viewportProperty.objectReferenceValue == null ||
                    ((RectTransform)viewportProperty.objectReferenceValue).transform.parent != transform)
                {
                    viewportIsNotChild = true;
                }
                
                if (scrollbarProperty.objectReferenceValue == null ||
                    ((Scrollbar)scrollbarProperty.objectReferenceValue).transform.parent != transform)
                {
                    scrollbarIsNotChild = true;
                }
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
            
            EditorGUILayout.PropertyField(axisProperty, EditorGUIUtility.TrTextContent("Scroll view axis"));
            EditorGUILayout.PropertyField(itemsSpacingProperty, EditorGUIUtility.TrTextContent("Items spacing"));
            EditorGUILayout.PropertyField(scrollbarProperty, EditorGUIUtility.TrTextContent("Scrollbar"));
            if (scrollbarProperty.objectReferenceValue && !scrollbarProperty.hasMultipleDifferentValues)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(scrollbarVisibilityProperty, EditorGUIUtility.TrTextContent("Visibility"));

                if ((ScrollRect.ScrollbarVisibility)scrollbarVisibilityProperty.enumValueIndex ==
                    ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport
                    && !scrollbarVisibilityProperty.hasMultipleDifferentValues)
                {
                    if (viewportIsNotChild || scrollbarIsNotChild)
                    {
                        EditorGUILayout.HelpBox(ERROR, MessageType.Error);
                    }
                    EditorGUILayout.PropertyField(scrollbarSpacingProperty, EditorGUIUtility.TrTextContent("Spacing"));
                }

                EditorGUI.indentLevel--;
            }
            
            serializedObject.ApplyModifiedProperties();
        }
    }
}