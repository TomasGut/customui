/*
 * CustomUI
 * ©Tomas Gut, 2025, All rights reserved.
 */

using System.Collections.Generic;
using System.Collections;
using System.Reflection;
using System;

using UnityEngine;
using UnityEditor;

using CustomUI;

namespace CustomUIEditor
{
    public static class CustomEditorUtils
    {
        public static void HeaderLabel(string labelName, Color bgColor = default)
        {
            EditorGUILayout.Space();

            // GUI.backgroundColor is global, so it has to be put back afterwards
            Color previousColor = GUI.backgroundColor;

            GUI.backgroundColor = bgColor == default ? Color.grey : bgColor;

            GUILayout.BeginVertical("box");
            EditorGUILayout.LabelField(labelName, EditorStyles.boldLabel);
            GUILayout.EndVertical();

            GUI.backgroundColor = previousColor;

            EditorGUILayout.Space();
        }
        
        public static void DrawChangeableField(UnityEngine.Object target, string fieldName, string label = null)
        {
            if (target == null || string.IsNullOrEmpty(fieldName)) return;

            var type = target.GetType();
            var field = type.GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

            if (field == null || field.GetCustomAttribute<ChangeableField>() == null) return;

            object value = field.GetValue(target);
            EditorGUI.BeginChangeCheck();

            label ??= ObjectNames.NicifyVariableName(fieldName);

            object newValue = DrawField(label, field.FieldType, value);

            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(target, $"Modify {fieldName}");
                field.SetValue(target, newValue);
                EditorUtility.SetDirty(target);
            }
            
            if (GUI.changed)
            {
                EditorUtility.SetDirty(target);
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                    UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
            }
        }

        private static object DrawField(string label, Type type, object value)
        {
            if (type == typeof(int))
                return EditorGUILayout.IntField(label, value != null ? (int)value : 0);
            if (type == typeof(float))
                return EditorGUILayout.FloatField(label, value != null ? (float)value : 0f);
            if (type == typeof(string))
                return EditorGUILayout.TextField(label, value != null ? (string)value : "");
            if (type == typeof(bool))
                return EditorGUILayout.Toggle(label, value != null ? (bool)value : false);
            if (type == typeof(Vector3))
                return EditorGUILayout.Vector3Field(label, value != null ? (Vector3)value : Vector3.zero);
            if (type == typeof(Color))
                return EditorGUILayout.ColorField(label, value != null ? (Color)value : Color.white);

            // Falls back to the first enum member when the value is null
            if (type.IsEnum)
            {
                return EditorGUILayout.EnumPopup(label, value != null ? (Enum)value : (Enum)Enum.GetValues(type).GetValue(0));
            }

            // Any UnityEngine.Object: GameObject, Transform, Graphic and so on
            if (typeof(UnityEngine.Object).IsAssignableFrom(type))
            {
                return EditorGUILayout.ObjectField(label, value as UnityEngine.Object, type, true);
            }
            
            if (typeof(IList).IsAssignableFrom(type))
            {
                Type elementType = type.IsArray ? type.GetElementType() : type.GetGenericArguments()[0];

                // Arrays cannot be resized in place, so both shapes are edited as a List
                // and converted back to the original type on the way out
                List<object> editableList = new List<object>();

                if (value is IEnumerable enumerable)
                {
                    foreach (var item in enumerable)
                        editableList.Add(item);
                }

                EditorGUILayout.LabelField(label);
                EditorGUI.indentLevel++;
                int newSize = EditorGUILayout.IntField("Size", editableList.Count);

                // Value types need an instance, reference types are left null for the user to fill
                while (editableList.Count < newSize)
                    editableList.Add(elementType.IsValueType ? Activator.CreateInstance(elementType) : null);
                while (editableList.Count > newSize)
                    editableList.RemoveAt(editableList.Count - 1);

                for (int i = 0; i < editableList.Count; i++)
                {
                    editableList[i] = DrawField($"Element {i}", elementType, editableList[i]);
                }

                EditorGUI.indentLevel--;

                if (type.IsArray)
                {
                    Array array = Array.CreateInstance(elementType, editableList.Count);
                    for (int i = 0; i < editableList.Count; i++)
                        array.SetValue(editableList[i], i);
                    return array;
                }

                IList finalList = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(elementType));
                foreach (var item in editableList)
                    finalList.Add(item);
                return finalList;
            }

            // A [Changeable] type draws its own [ChangeableField] members, one level deeper
            if (type.GetCustomAttribute<Changeable>() != null)
            {
                EditorGUILayout.LabelField(label);
                EditorGUI.indentLevel++;
                foreach (var f in type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
                {
                    if (f.GetCustomAttribute<ChangeableField>() == null) continue;
                    var val = f.GetValue(value);
                    var newVal = DrawField(f.Name, f.FieldType, val);
                    f.SetValue(value, newVal);
                }
                EditorGUI.indentLevel--;
                return value;
            }

            EditorGUILayout.LabelField(label, $"Unsupported Type: {type.Name}");
            return value;
        }
        
        /*
        public static void DrawChangeableField(UnityEngine.Object targetObject, string fieldName, string label = null)
        {
            if (targetObject == null || string.IsNullOrEmpty(fieldName)) return;

            BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            FieldInfo fieldInfo = targetObject.GetType().GetField(fieldName, flags);
            if (fieldInfo == null) return;

            object value = fieldInfo.GetValue(targetObject);
            if (value == null) return;

            Type fieldType = fieldInfo.FieldType;

            if (fieldType.IsArray)
            {
                Type elementType = fieldType.GetElementType();
                if (elementType.IsValueType && elementType.GetCustomAttribute<ChangeableStruct>() != null)
                {
                    DrawChangeableStructArray(targetObject, fieldInfo, value as Array, label);
                    return;
                }
            }
            else if (fieldType.IsValueType && fieldType.GetCustomAttribute<ChangeableStruct>() != null)
            {
                DrawSingleChangeableStruct(targetObject, fieldInfo, value, label);
                return;
            }

            // Fallback for non-structs (not your case, but safe)
            object newValue = DrawManualField(label ?? ObjectNames.NicifyVariableName(fieldName), value, fieldType);
            if (!Equals(value, newValue))
            {
                Undo.RecordObject(targetObject, $"Edit {fieldName}");
                fieldInfo.SetValue(targetObject, newValue);
                EditorUtility.SetDirty(targetObject);
            }
        }

        private static void DrawSingleChangeableStruct(UnityEngine.Object targetObject, FieldInfo fieldInfo, object structValue, string label)
        {
            Type structType = fieldInfo.FieldType;
            object boxed = structValue;
            bool changed = false;

            EditorGUILayout.LabelField(label ?? ObjectNames.NicifyVariableName(fieldInfo.Name), EditorStyles.boldLabel);
            EditorGUI.indentLevel++;

            foreach (FieldInfo field in structType.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            {
                if (field.GetCustomAttribute<Changeable>() == null)
                    continue;

                object oldValue = field.GetValue(boxed);
                object newValue = DrawManualField(ObjectNames.NicifyVariableName(field.Name), oldValue, field.FieldType);

                if (!Equals(oldValue, newValue))
                {
                    field.SetValueDirect(__makeref(boxed), newValue);
                    changed = true;
                }
            }

            if (changed)
            {
                Undo.RecordObject(targetObject, $"Edit {fieldInfo.Name}");
                fieldInfo.SetValue(targetObject, boxed);
                EditorUtility.SetDirty(targetObject);
            }

            EditorGUI.indentLevel--;
        }

        private static void DrawChangeableStructArray(UnityEngine.Object targetObject, FieldInfo fieldInfo, Array array, string label)
        {
            Type elementType = fieldInfo.FieldType.GetElementType();
            bool changed = false;

            EditorGUILayout.LabelField(label ?? ObjectNames.NicifyVariableName(fieldInfo.Name), EditorStyles.boldLabel);
            EditorGUI.indentLevel++;

            int newLength = EditorGUILayout.IntField("Size", array.Length);
            if (newLength != array.Length)
            {
                Array resized = Array.CreateInstance(elementType, newLength);
                for (int i = 0; i < Math.Min(newLength, array.Length); i++)
                    resized.SetValue(array.GetValue(i), i);
                array = resized;
                changed = true;
            }

            for (int i = 0; i < array.Length; i++)
            {
                object boxed = array.GetValue(i);
                EditorGUILayout.LabelField($"Element {i}", EditorStyles.boldLabel);
                EditorGUI.indentLevel++;

                foreach (FieldInfo field in elementType.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                {
                    if (field.GetCustomAttribute<Changeable>() == null)
                        continue;

                    object oldValue = field.GetValue(boxed);
                    object newValue = DrawManualField(ObjectNames.NicifyVariableName(field.Name), oldValue, field.FieldType);

                    if (!Equals(oldValue, newValue))
                    {
                        field.SetValueDirect(__makeref(boxed), newValue);
                        changed = true;
                    }
                }

                array.SetValue(boxed, i);
                EditorGUI.indentLevel--;
            }

            if (changed)
            {
                Undo.RecordObject(targetObject, $"Edit {fieldInfo.Name}");
                fieldInfo.SetValue(targetObject, array);
                EditorUtility.SetDirty(targetObject);
            }

            EditorGUI.indentLevel--;
        }

        public static object DrawManualField(string label, object value, Type type)
        {
            if (type == typeof(int))
                return EditorGUILayout.IntField(label, (int)value);
            if (type == typeof(float))
                return EditorGUILayout.FloatField(label, (float)value);
            if (type == typeof(string))
                return EditorGUILayout.TextField(label, (string)value);
            if (type == typeof(bool))
                return EditorGUILayout.Toggle(label, (bool)value);
            if (type.IsEnum)
                return EditorGUILayout.EnumPopup(label, (Enum)value);
            if (typeof(UnityEngine.Object).IsAssignableFrom(type))
                return EditorGUILayout.ObjectField(label, value as UnityEngine.Object, type, true);

            if (type.IsArray && typeof(UnityEngine.Object).IsAssignableFrom(type.GetElementType()))
            {
                UnityEngine.Object[] array = value as UnityEngine.Object[] ?? Array.Empty<UnityEngine.Object>();
                Type elementType = type.GetElementType();

                int newLength = EditorGUILayout.IntField(label + " Size", array.Length);
                if (newLength != array.Length)
                {
                    UnityEngine.Object[] resized = new UnityEngine.Object[newLength];
                    for (int i = 0; i < Math.Min(array.Length, newLength); i++)
                        resized[i] = array[i];
                    array = resized;
                }

                EditorGUI.indentLevel++;
                for (int i = 0; i < array.Length; i++)
                {
                    array[i] = EditorGUILayout.ObjectField($"{label} [{i}]", array[i], elementType, true);
                }
                EditorGUI.indentLevel--;

                return array;
            }

            EditorGUILayout.LabelField(label, $"Unsupported type: {type.Name}");
            return value;
        }
        */
    }
}