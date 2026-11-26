using UnityEngine;

namespace CustomUI
{
    public class CustomMathfUtils
    {
        public static float RoundStep(float value, float step)
        {
            if (step == 0f)
                return value;
        
            return Mathf.Round(value / step) * step;
        }
        
        /// <summary>
        /// Absolute epsilon compare. Cheaper than Mathf.Approximately, but only valid for small values.
        /// </summary>
        public static bool ApproximatelyAbsolute(float a, float b, float epsilon = 0.0001f)
        {
            float diff = a - b;
            return (diff < 0 ? -diff : diff) < epsilon;
        }
    }
}
