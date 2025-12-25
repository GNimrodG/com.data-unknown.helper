using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;

namespace DataUnknown.Helper.Editor
{
    public class AnimationKeyDuplicator : EditorWindow
    {
        private AnimationClip sourceClip;
        private string sourceObjectPath = "";
        private string targetObjectPath = "";
        private Vector2 scrollPosition;
        private Dictionary<string, bool> propertySelection = new Dictionary<string, bool>();
        private List<string> availableProperties = new List<string>();

        [MenuItem("Tools/data_unknown/Animation Key Duplicator")]
        public static void ShowWindow()
        {
            GetWindow<AnimationKeyDuplicator>("Animation Key Duplicator");
        }

        private void OnGUI()
        {
            GUILayout.Label("Animation Key Duplicator", EditorStyles.boldLabel);
            EditorGUILayout.Space();

            EditorGUILayout.HelpBox(
                "This tool duplicates animation keys from one object to another within the same animation clip. " +
                "Select an animation clip, specify the source object path, then choose which properties to duplicate to the target object.",
                MessageType.Info);

            EditorGUILayout.Space();

            // Animation Clip Selection
            AnimationClip newClip = (AnimationClip)EditorGUILayout.ObjectField(
                "Animation Clip",
                sourceClip,
                typeof(AnimationClip),
                false);

            if (newClip != sourceClip)
            {
                sourceClip = newClip;
                RefreshProperties();
            }

            EditorGUILayout.Space();

            // Source Object Path
            EditorGUILayout.BeginHorizontal();
            sourceObjectPath = EditorGUILayout.TextField("Source Object Path", sourceObjectPath);
            if (GUILayout.Button("Refresh", GUILayout.Width(70)))
            {
                RefreshProperties();
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.HelpBox("Example: 'Body' or 'Armature/Body'", MessageType.None);

            EditorGUILayout.Space();

            // Target Object Path
            targetObjectPath = EditorGUILayout.TextField("Target Object Path", targetObjectPath);
            EditorGUILayout.HelpBox("Example: 'SecondBody' or 'Effects/GlowSticks'", MessageType.None);

            EditorGUILayout.Space();

            // Property Selection
            if (availableProperties.Count > 0)
            {
                GUILayout.Label("Select Properties to Duplicate:", EditorStyles.boldLabel);

                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Select All"))
                {
                    foreach (var key in propertySelection.Keys.ToList())
                    {
                        propertySelection[key] = true;
                    }
                }
                if (GUILayout.Button("Select None"))
                {
                    foreach (var key in propertySelection.Keys.ToList())
                    {
                        propertySelection[key] = false;
                    }
                }
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.Space();

                scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition, GUILayout.Height(200));
                foreach (var property in availableProperties)
                {
                    if (!propertySelection.ContainsKey(property))
                    {
                        propertySelection[property] = false;
                    }
                    propertySelection[property] = EditorGUILayout.ToggleLeft(property, propertySelection[property]);
                }
                EditorGUILayout.EndScrollView();
            }
            else if (sourceClip != null && !string.IsNullOrEmpty(sourceObjectPath))
            {
                EditorGUILayout.HelpBox("No properties found for the specified source object path.", MessageType.Warning);
            }

            EditorGUILayout.Space();

            // Duplicate Button
            GUI.enabled = sourceClip != null && !string.IsNullOrEmpty(sourceObjectPath) &&
                         !string.IsNullOrEmpty(targetObjectPath) &&
                         propertySelection.Any(p => p.Value);

            if (GUILayout.Button("Duplicate Selected Keys", GUILayout.Height(30)))
            {
                DuplicateKeys();
            }

            GUI.enabled = true;
        }

        private void RefreshProperties()
        {
            availableProperties.Clear();
            propertySelection.Clear();

            if (sourceClip == null || string.IsNullOrEmpty(sourceObjectPath))
                return;

            // Get float curve bindings (includes material properties)
            EditorCurveBinding[] floatBindings = AnimationUtility.GetCurveBindings(sourceClip);

            // Get object reference bindings
            EditorCurveBinding[] objectBindings = AnimationUtility.GetObjectReferenceCurveBindings(sourceClip);

            Debug.Log($"[Animation Key Duplicator] Found {floatBindings.Length} float curves and {objectBindings.Length} object reference curves");

            // Process float curves
            foreach (var binding in floatBindings)
            {
                if (binding.path == sourceObjectPath)
                {
                    string propertyName = $"{binding.propertyName} (Type: {binding.type.Name})";
                    if (!availableProperties.Contains(propertyName))
                    {
                        availableProperties.Add(propertyName);
                        propertySelection[propertyName] = false;
                        Debug.Log($"[Animation Key Duplicator] Found property: {binding.propertyName} on {binding.type.Name}");
                    }
                }
            }

            // Process object reference curves
            foreach (var binding in objectBindings)
            {
                if (binding.path == sourceObjectPath)
                {
                    string propertyName = $"[OBJ] {binding.propertyName} (Type: {binding.type.Name})";
                    if (!availableProperties.Contains(propertyName))
                    {
                        availableProperties.Add(propertyName);
                        propertySelection[propertyName] = false;
                        Debug.Log($"[Animation Key Duplicator] Found object reference: {binding.propertyName} on {binding.type.Name}");
                    }
                }
            }

            availableProperties.Sort();

            if (availableProperties.Count == 0)
            {
                Debug.LogWarning($"[Animation Key Duplicator] No properties found for path '{sourceObjectPath}'. Available paths in clip:");
                foreach (var binding in floatBindings.Concat(objectBindings).Take(20))
                {
                    Debug.Log($"  - Path: '{binding.path}' | Property: {binding.propertyName} | Type: {binding.type.Name}");
                }
            }
        }

        private void DuplicateKeys()
        {
            if (sourceClip == null)
            {
                EditorUtility.DisplayDialog("Error", "No animation clip selected.", "OK");
                return;
            }

            int duplicatedCount = 0;

            // Get both float and object reference bindings
            EditorCurveBinding[] floatBindings = AnimationUtility.GetCurveBindings(sourceClip);
            EditorCurveBinding[] objectBindings = AnimationUtility.GetObjectReferenceCurveBindings(sourceClip);

            Undo.RecordObject(sourceClip, "Duplicate Animation Keys");

            // Process float curves (includes material properties)
            foreach (var binding in floatBindings)
            {
                if (binding.path == sourceObjectPath)
                {
                    string propertyKey = $"{binding.propertyName} (Type: {binding.type.Name})";

                    if (propertySelection.ContainsKey(propertyKey) && propertySelection[propertyKey])
                    {
                        AnimationCurve curve = AnimationUtility.GetEditorCurve(sourceClip, binding);

                        if (curve != null)
                        {
                            // Create new binding for target object
                            EditorCurveBinding newBinding = EditorCurveBinding.FloatCurve(
                                targetObjectPath,
                                binding.type,
                                binding.propertyName
                            );

                            // Copy the curve to the new binding
                            AnimationCurve newCurve = new AnimationCurve(curve.keys);
                            newCurve.preWrapMode = curve.preWrapMode;
                            newCurve.postWrapMode = curve.postWrapMode;

                            AnimationUtility.SetEditorCurve(sourceClip, newBinding, newCurve);
                            duplicatedCount++;

                            Debug.Log($"[Animation Key Duplicator] Duplicated '{binding.propertyName}' from '{sourceObjectPath}' to '{targetObjectPath}'");
                        }
                    }
                }
            }

            // Process object reference curves
            foreach (var binding in objectBindings)
            {
                if (binding.path == sourceObjectPath)
                {
                    string propertyKey = $"[OBJ] {binding.propertyName} (Type: {binding.type.Name})";

                    if (propertySelection.ContainsKey(propertyKey) && propertySelection[propertyKey])
                    {
                        ObjectReferenceKeyframe[] keyframes = AnimationUtility.GetObjectReferenceCurve(sourceClip, binding);

                        if (keyframes != null && keyframes.Length > 0)
                        {
                            // Create new binding for target object
                            EditorCurveBinding newBinding = EditorCurveBinding.PPtrCurve(
                                targetObjectPath,
                                binding.type,
                                binding.propertyName
                            );

                            // Copy the object reference curve
                            AnimationUtility.SetObjectReferenceCurve(sourceClip, newBinding, keyframes);
                            duplicatedCount++;

                            Debug.Log($"[Animation Key Duplicator] Duplicated object reference '{binding.propertyName}' from '{sourceObjectPath}' to '{targetObjectPath}'");
                        }
                    }
                }
            }

            EditorUtility.SetDirty(sourceClip);
            AssetDatabase.SaveAssets();

            // EditorUtility.DisplayDialog(
            //     "Success",
            //     $"Successfully duplicated {duplicatedCount} animation curve(s) from '{sourceObjectPath}' to '{targetObjectPath}'.",
            //     "OK");

            Debug.Log($"[Animation Key Duplicator] Duplicated {duplicatedCount} total curves to '{targetObjectPath}'");
        }
    }
}
