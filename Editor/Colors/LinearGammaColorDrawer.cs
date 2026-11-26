/*
 * CustomUI
 * ©Tomas Gut, 2025, All rights reserved.
 */

using UnityEditor;
using UnityEngine;

namespace CustomUIEditor.Colors
{
    [CustomPropertyDrawer(typeof(Color))]
    public class LinearGammaColorDrawer : PropertyDrawer
    {
        private string linearHexInput;
        private string gammaHexInput;

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.BeginProperty(position, label, property);

            Rect colorRect = new Rect(position.x, position.y, position.width, position.height * 0.5f);
            Rect linearLabelRect = new Rect(position.x + position.width * 0.4f, position.y + position.height * 0.5f, position.width * 0.1f, position.height * 0.5f);
            Rect linearHexRect = new Rect(position.x + position.width * 0.5f, position.y + position.height * 0.5f, position.width * 0.18f, position.height * 0.5f);
            Rect gammaLabelRect = new Rect(position.x + position.width * 0.7f, position.y + position.height * 0.5f, position.width * 0.1f, position.height * 0.5f);
            Rect gammaHexRect = new Rect(position.x + position.width * 0.8f, position.y + position.height * 0.5f, position.width * 0.18f, position.height * 0.5f);

            Color col = property.colorValue;
            bool changed = false;

            // Seed the text boxes on the first draw, they hold the user's typing after that
            if (string.IsNullOrEmpty(linearHexInput))
            {
                linearHexInput = "#" + ColorToString(col, ColorSpace.Linear);
            }
            if (string.IsNullOrEmpty(gammaHexInput))
            {
                gammaHexInput = "#" + ColorToString(col, ColorSpace.Gamma);
            }

            // Picker on the top row. Editing it rewrites both hex boxes
            EditorGUI.BeginChangeCheck();
            Color newCol = EditorGUI.ColorField(colorRect, label, col, true, true, false);
            if (EditorGUI.EndChangeCheck())
            {
                col = newCol;
                linearHexInput = "#" + ColorToString(col, ColorSpace.Linear);
                gammaHexInput = "#" + ColorToString(col, ColorSpace.Gamma);
                changed = true;
            }

            GUIStyle textStyle = new GUIStyle(GUI.skin.label) {alignment = TextAnchor.MiddleCenter};

            // Both hex boxes on the bottom row, each converted from its own space
            EditorGUI.BeginChangeCheck();

            EditorGUI.LabelField(linearLabelRect, "Linear", textStyle);
            string newLinHex = EnsureHash(EditorGUI.TextField(linearHexRect, linearHexInput));

            if (EditorGUI.EndChangeCheck())
            {
                linearHexInput = newLinHex;
                if (ColorUtility.TryParseHtmlString(linearHexInput, out Color linParsed))
                {
                    col = GetCorrectColor(linParsed, ColorSpace.Linear);
                    changed = true;
                }
            }

            EditorGUI.BeginChangeCheck();

            EditorGUI.LabelField(gammaLabelRect, "Gamma", textStyle);
            string newGamHex = EnsureHash(EditorGUI.TextField(gammaHexRect, gammaHexInput));

            if (EditorGUI.EndChangeCheck())
            {
                gammaHexInput = newGamHex;
                if (ColorUtility.TryParseHtmlString(gammaHexInput, out Color gamParsed))
                {
                    col = GetCorrectColor(gamParsed, ColorSpace.Gamma);
                    changed = true;
                }
            }

            // Writing unconditionally would dirty the object on every repaint
            if (changed)
            {
                property.colorValue = col;
            }

            EditorGUI.EndProperty();
        }

        private string ColorToString(Color col, ColorSpace wantedSpace)
        {
            switch (QualitySettings.activeColorSpace)
            {
                case ColorSpace.Linear:
                    return wantedSpace switch
                    {
                        ColorSpace.Linear => ColorUtility.ToHtmlStringRGBA(col),
                        ColorSpace.Gamma => ColorUtility.ToHtmlStringRGBA(col.gamma)
                    };
                case ColorSpace.Gamma:
                    return wantedSpace switch
                    {
                        ColorSpace.Linear => ColorUtility.ToHtmlStringRGBA(col.linear),
                        ColorSpace.Gamma => ColorUtility.ToHtmlStringRGBA(col)
                    };
            }

            Debug.LogError("Invalid active color space");
            return "000000";
        }

        private Color GetCorrectColor(Color col, ColorSpace fromSpace)
        {
            switch (QualitySettings.activeColorSpace)
            {
                case ColorSpace.Linear:
                    return fromSpace switch
                    {
                        ColorSpace.Linear => col,
                        ColorSpace.Gamma => col.linear
                    };
                case ColorSpace.Gamma:
                    return fromSpace switch
                    {
                        ColorSpace.Linear => col.gamma,
                        ColorSpace.Gamma => col
                    };
            }

            Debug.LogError("Invalid active color space");
            return new Color();
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            return EditorGUIUtility.singleLineHeight * 2 + EditorGUIUtility.standardVerticalSpacing;
        }

        /// <summary>
        /// Prefixes '#' so TryParseHtmlString accepts the input. Empty text becomes opaque black.
        /// </summary>
        private string EnsureHash(string hex)
        {
            if (string.IsNullOrEmpty(hex))
                return "#000000FF";

            if (!hex.StartsWith("#"))
            {
                hex = "#" + hex;
            }

            return hex;
        }
    }
}
