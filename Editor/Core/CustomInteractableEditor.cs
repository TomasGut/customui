/*
 * Custom UI
 * ©Tomas Gut, 2025, All rights reserved.
 */

using System.Reflection;
using System.Collections.Generic;

using UnityEditorInternal;
using UnityEditor.AnimatedValues;
using UnityEditor.UI;
using UnityEditor;

using UnityEngine;

using CustomUI.Core;

namespace CustomUIEditor.Core
{
    [CustomEditor(typeof(CustomInteractable), true)]
    [CanEditMultipleObjects]
	public class CustomInteractableEditor : Editor
    {
        private SerializedProperty interactableProperty;
        private SerializedProperty isNavigableProperty;
        private SerializedProperty upNavEnabledProperty;
        private SerializedProperty downNavEnabledProperty;
        private SerializedProperty leftNavEnabledProperty;
        private SerializedProperty rightNavEnabledProperty;
        private SerializedProperty upInteractableProperty;
        private SerializedProperty downInteractableProperty;
        private SerializedProperty leftInteractableProperty;
        private SerializedProperty rightInteractableProperty;
        
        private SerializedProperty highlightOverSelectedProperty;
        private SerializedProperty transitionProperty;
        private SerializedProperty targetedGraphicsStylesProperty;
        private SerializedProperty materialTargetsProperty;
        private SerializedProperty transitionTriggersProperty;

        private ReorderableList reorderableList;
        
        private readonly AnimBool showColorTint = new AnimBool();
        private readonly AnimBool showAnimTransition = new AnimBool();

        // Properties this editor already draws by hand, so the auto-display pass below skips them.
        // Keep it in sync with OnEnable, that is what lets derived classes work without their own editor.
        private string[] propertyPathToExcludeForChildClasses;

        private CustomInteractable script;
        
        private Dictionary<string, SerializedProperty> propertyCache;
        private List<FieldInfo> allChildFields = new List<FieldInfo>();
        protected HashSet<string> fieldsToExcludeFromAutoDisplay = new HashSet<string>();
        
        protected virtual void OnEnable()
        {
            script = (CustomInteractable)target;
            
            interactableProperty = serializedObject.FindProperty("interactableValue");
            isNavigableProperty = serializedObject.FindProperty("isNavigableValue");
            upNavEnabledProperty = serializedObject.FindProperty("upNavEnabled");
            downNavEnabledProperty = serializedObject.FindProperty("downNavEnabled");
            leftNavEnabledProperty = serializedObject.FindProperty("leftNavEnabled");
            rightNavEnabledProperty = serializedObject.FindProperty("rightNavEnabled");
            upInteractableProperty = serializedObject.FindProperty("upInteractable");
            downInteractableProperty = serializedObject.FindProperty("downInteractable");
            leftInteractableProperty = serializedObject.FindProperty("leftInteractable");
            rightInteractableProperty = serializedObject.FindProperty("rightInteractable");
            
            highlightOverSelectedProperty = serializedObject.FindProperty("highlightOverSelected");
            transitionProperty = serializedObject.FindProperty("transitionValue");
            targetedGraphicsStylesProperty = serializedObject.FindProperty("targetedGraphicsStyles");
            materialTargetsProperty = serializedObject.FindProperty("materialTargetsValue");
            transitionTriggersProperty = serializedObject.FindProperty("transitionTriggersBlockValue");

            propertyPathToExcludeForChildClasses = new[]
            {
                isNavigableProperty.propertyPath,
                upNavEnabledProperty.propertyPath,
                downNavEnabledProperty.propertyPath,
                leftNavEnabledProperty.propertyPath,
                rightNavEnabledProperty.propertyPath,
                upInteractableProperty.propertyPath,
                downInteractableProperty.propertyPath,
                leftInteractableProperty.propertyPath,
                rightInteractableProperty.propertyPath,
                
                interactableProperty.propertyPath,
                transitionProperty.propertyPath,
                targetedGraphicsStylesProperty.propertyPath,
                materialTargetsProperty.propertyPath,
                transitionTriggersProperty.propertyPath,
            };

            CustomTransition trans = GetTransition();
            showColorTint.value = (trans == CustomTransition.ColorTint);
            showAnimTransition.value = (trans == CustomTransition.Animation);

            showColorTint.valueChanged.AddListener(Repaint);
            
            // Header off, the section already has one from HeaderLabel
            reorderableList = new ReorderableList(serializedObject, targetedGraphicsStylesProperty, true, false, true, true);

            reorderableList.drawElementCallback = (Rect rect, int index, bool isActive, bool isFocused) =>
            {
                SerializedProperty element = targetedGraphicsStylesProperty.GetArrayElementAtIndex(index);
                rect.y += 2;

                EditorGUI.PropertyField(rect, element, new GUIContent($"Element {index}"), true); // true = show foldout
            };

            // Rows grow and shrink as elements are expanded, so the height has to be measured
            reorderableList.elementHeightCallback = (int index) =>
            {
                SerializedProperty element = targetedGraphicsStylesProperty.GetArrayElementAtIndex(index);
                return EditorGUI.GetPropertyHeight(element, true) + 6f; // padding
            };

            // Empty callback rather than no header, the list still reserves the row
            reorderableList.drawHeaderCallback = (Rect rect) => { };
            
            CacheChildClassProperties();
        }

        protected virtual void OnDisable()
        {
            showColorTint.valueChanged.RemoveListener(Repaint);
        }

        private CustomTransition GetTransition()
        {
            return script.transition;
        }

        public override void OnInspectorGUI()
        {
            CustomInteractable targetObject = (CustomInteractable)target;
            
            serializedObject.Update();

            CustomEditorUtils.HeaderLabel("Interactable Properties");

            EditorGUILayout.PropertyField(interactableProperty);
            
            EditorGUILayout.PropertyField(isNavigableProperty, EditorGUIUtility.TrTextContent("Is Navigable"));
            if (isNavigableProperty.boolValue)
            {
                ++EditorGUI.indentLevel;
                {
                    NavigationRow("Up navigation", upNavEnabledProperty, upInteractableProperty);
                    NavigationRow("Down navigation", downNavEnabledProperty, downInteractableProperty);
                    NavigationRow("Left navigation", leftNavEnabledProperty, leftInteractableProperty);
                    NavigationRow("Right navigation", rightNavEnabledProperty, rightInteractableProperty);
                }
                --EditorGUI.indentLevel;
            }
            
            EditorGUILayout.Space();
            
            EditorGUILayout.PropertyField(highlightOverSelectedProperty);
            EditorGUILayout.PropertyField(transitionProperty);

            CustomTransition transitionValue = GetTransition();
            showColorTint.target = (transitionValue == CustomTransition.ColorTint);
            showAnimTransition.target = (transitionValue == CustomTransition.Animation);

            ++EditorGUI.indentLevel;
            {
                switch (transitionValue)
                {
                    case CustomTransition.ColorTint:
                        EditorGUILayout.PropertyField(targetedGraphicsStylesProperty);
                        break;
                    
                    case CustomTransition.Material:
                        EditorGUILayout.PropertyField(materialTargetsProperty);
                        EditorGUILayout.PropertyField(transitionTriggersProperty);
                        break;
                    
                    case CustomTransition.Animation:
                        EditorGUILayout.PropertyField(transitionTriggersProperty);
                        break;
                }
            }
            --EditorGUI.indentLevel;

            EditorGUILayout.Space();
            
            // Draws whatever a subclass added on its own, so a CustomInteractable-derived
            // component needs no editor of its own.
            DrawChildClassProperties();

            serializedObject.ApplyModifiedProperties();
        }

        private void CacheChildClassProperties()
        {
            propertyCache = new Dictionary<string, SerializedProperty>();
            allChildFields = new List<FieldInfo>();
            
            // A plain CustomInteractable has no extra fields, so there is nothing to cache
            if (!IsDerivedSelectableEditor())
                return;

            System.Type currentType = target.GetType();
            System.Type baseType = typeof(CustomInteractable);

            // Stop at CustomInteractable, everything from there down is drawn by hand above.
            // InsertRange keeps base-class fields ahead of the subclass ones.
            while (currentType != null && currentType != baseType && currentType != typeof(MonoBehaviour))
            {
                FieldInfo[] fields = currentType.GetFields(
                    BindingFlags.Public | 
                    BindingFlags.NonPublic | 
                    BindingFlags.Instance | 
                    BindingFlags.DeclaredOnly
                );
                
                allChildFields.InsertRange(0, fields);
                currentType = currentType.BaseType;
            }
            
            // Look up each field's SerializedProperty once, rather than per repaint
            SerializedProperty prop = serializedObject.GetIterator();
            if (prop.NextVisible(true))
            {
                do
                {
                    propertyCache[prop.name] = serializedObject.FindProperty(prop.name);
                }
                while (prop.NextVisible(false));
            }
        }
        
        private void DrawChildClassProperties()
        {
            // Nothing was cached for a plain CustomInteractable, so fall back to Unity's own drawing
            if (!IsDerivedSelectableEditor())
            {
                DrawPropertiesExcluding(serializedObject, propertyPathToExcludeForChildClasses);
                return;
            }

            if (allChildFields.Count == 0)
                return;
            
            System.Type lastType = null;
            
            foreach (FieldInfo field in allChildFields)
            {
                if (!IsSerializedField(field))
                    continue;
                
                if (fieldsToExcludeFromAutoDisplay.Contains(field.Name))
                    continue;
                
                // Fields arrive grouped by declaring type, so a change of type starts a new section
                if (field.DeclaringType != lastType)
                {
                    if (lastType != null)
                        EditorGUILayout.Space(10);

                    // "CustomButton" reads as "Custom Button"
                    string niceName = ObjectNames.NicifyVariableName(field.DeclaringType.Name);
                    CustomEditorUtils.HeaderLabel(niceName + " Properties");
    
                    lastType = field.DeclaringType;
                }
                
                HeaderAttribute headerAttr = field.GetCustomAttribute<HeaderAttribute>();
                /*
                // Check for Header attribute
                if (headerAttr != null)
                {
                    //EditorGUILayout.Space();
                    //EditorGUILayout.LabelField(headerAttr.header, EditorStyles.boldLabel);
                    EditorGUILayout.Space();
                }
                
                // Check for Space attribute
                SpaceAttribute spaceAttr = field.GetCustomAttribute<SpaceAttribute>();
                if (spaceAttr != null)
                {
                    EditorGUILayout.Space(spaceAttr.height);
                }
                 */
                
                // Carry the field's tooltip over, PropertyField below only gets our GUIContent
                TooltipAttribute tooltipAttr = field.GetCustomAttribute<TooltipAttribute>();
                GUIContent label = tooltipAttr != null 
                                    ? new GUIContent(ObjectNames.NicifyVariableName(field.Name), tooltipAttr.tooltip)
                                    : new GUIContent(ObjectNames.NicifyVariableName(field.Name));
                
                // A field with no cached property is not actually serialized, so skip it
                if (propertyCache.TryGetValue(field.Name, out SerializedProperty prop))
                {
                    EditorGUILayout.PropertyField(prop, label, true);
                }
            }
            
            EditorGUILayout.Space();
        }
        
        private bool IsSerializedField(FieldInfo field)
        {
            // Public instance fields serialize unless opted out
            if (field.IsPublic && !field.IsStatic && !field.IsNotSerialized)
                return true;

            // Anything else needs [SerializeField]
            if (field.GetCustomAttribute<SerializeField>() != null)
                return true;
            
            return false;
        }

        private void NavigationRow(string name, SerializedProperty boolProperty, SerializedProperty referenceProperty)
        {
            float labelWidth = EditorGUIUtility.currentViewWidth * 0.5f - EditorGUIUtility.currentViewWidth * 0.1f; 
            
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(name, GUILayout.Width(labelWidth));
            EditorGUILayout.PropertyField(boolProperty, GUIContent.none, GUILayout.Width(20));
            EditorGUILayout.PropertyField(referenceProperty, GUIContent.none);
            EditorGUILayout.EndHorizontal();
        }

        private bool IsDerivedSelectableEditor()
        {
            return GetType() != typeof(SelectableEditor);
        }
    }
}
