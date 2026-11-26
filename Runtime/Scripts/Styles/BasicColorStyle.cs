/*
 * Custom UI
 * ©Tomas Gut, 2025, All rights reserved.
 */

using UnityEngine;
using UnityEngine.UI;

using CustomUI.Data;

namespace CustomUI.Styles
{
    [CreateAssetMenu(fileName = "BasicColorStyle", menuName = "Custom Ui/BasicColorStyle")]
    public class BasicColorStyle : ScriptableObject
    {
        public CustomColorBlock colors = new CustomColorBlock()
        {
            normalColor = new Color32(228, 42, 43, 255),
            highlightedColor = new Color32(255, 82, 82, 255),
            pressedColor = new Color32(255, 82, 82, 255),
            selectedColor = new Color32(245, 245, 245, 255),
            lockedColor = new Color32(81, 81, 81, 255),
            disabledColor = new Color32(81, 81, 81, 255),
            colorMultiplier = 1.0f,
            fadeDuration = 0.1f
        };
    }
}