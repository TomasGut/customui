using System.Collections.Generic;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

namespace CustomUIEditor.Packages
{
    [InitializeOnLoad]
    public class LocalizationPackageDetector
    {
        private const string DEFINE_SYMBOL = "UNITY_LOCALIZATION";
        private const string PACKAGE_NAME = "com.unity.localization";
    
        private static ListRequest listRequest;

        static LocalizationPackageDetector()
        {
            CheckForPackage();
            
            // Both events, so the symbol tracks a package being added and removed
            UnityEditor.PackageManager.Events.registeringPackages += OnPackagesRegistering;
            UnityEditor.PackageManager.Events.registeredPackages += OnPackagesRegistered;
        }

        [MenuItem("Tools/Localization/Check Package Installation")]
        public static void ManualCheck()
        {
            CheckForPackage();
        }

        private static void OnPackagesRegistering(PackageRegistrationEventArgs args)
        {
            CheckForPackage();
        }

        private static void OnPackagesRegistered(PackageRegistrationEventArgs args)
        {
            CheckForPackage();
        }

        private static void CheckForPackage()
        {
            listRequest = Client.List();
            EditorApplication.update += OnEditorUpdate;
        }

        private static void OnEditorUpdate()
        {
            if (!listRequest.IsCompleted) return;

            EditorApplication.update -= OnEditorUpdate;

            if (listRequest.Status == StatusCode.Success)
            {
                bool hasLocalization = false;
                
                foreach (UnityEditor.PackageManager.PackageInfo package in listRequest.Result)
                {
                    if (package.name == PACKAGE_NAME)
                    {
                        hasLocalization = true;
                        break;
                    }
                }

                UpdateDefineSymbol(hasLocalization);
            }
        }

        private static void UpdateDefineSymbol(bool shouldAdd)
        {
            BuildTargetGroup buildTargetGroup = EditorUserBuildSettings.selectedBuildTargetGroup;
            string definesString = PlayerSettings.GetScriptingDefineSymbolsForGroup(buildTargetGroup);
            string[] definesArray = definesString.Split(';');
            List<string> definesList = new List<string>(definesArray);
            
            bool hasDefine = definesList.Contains(DEFINE_SYMBOL);

            if (shouldAdd && !hasDefine)
            {
                definesList.Add(DEFINE_SYMBOL);
                string newDefines = string.Join(";", definesList.ToArray());
                PlayerSettings.SetScriptingDefineSymbolsForGroup(buildTargetGroup, newDefines);
                UnityEngine.Debug.Log("Added define symbol: " + DEFINE_SYMBOL);
            }
            else if (!shouldAdd && hasDefine)
            {
                definesList.Remove(DEFINE_SYMBOL);
                string newDefines = string.Join(";", definesList.ToArray());
                PlayerSettings.SetScriptingDefineSymbolsForGroup(buildTargetGroup, newDefines);
                UnityEngine.Debug.Log("Removed define symbol: " + DEFINE_SYMBOL);
            }
        }
    }
}
