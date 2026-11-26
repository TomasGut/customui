/*
 * Custom UI
 * ©Tomas Gut, 2025, All rights reserved.
 */

#if UNITY_LOCALIZATION
using UnityEngine.Localization;
#endif

namespace CustomUI.Data
{
    public class IdentifiableData
    {
        public uint id { get; private set; }
#if UNITY_LOCALIZATION
        public LocalizedString name { get; private set; }
#else
        public string name { get; private set; }
#endif

        public IdentifiableData(uint inId,
#if UNITY_LOCALIZATION
            LocalizedString inName
#else
            string inName
#endif
        )
        {
            this.id = inId;
            this.name = inName;
        }
    }
}
