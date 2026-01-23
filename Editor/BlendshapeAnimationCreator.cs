using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;

namespace DataUnknown.Helper.Editor
{
    public class BlendshapeAnimationCreator : EditorWindow
    {
        private AnimationClip targetClip;
        private List<SkinnedMeshRenderer> targetObjects = new List<SkinnedMeshRenderer>();
        private Vector2 scrollPosition;
        private Vector2 objectScrollPosition;
        private Dictionary<string, bool> blendshapeSelection = new Dictionary<string, bool>();
        private string blendshapeSearchFilter = "";
        private List<string> availableBlendshapes = new List<string>();
        private float startValue = 0f;
        private float endValue = 100f;
        private float startTime = 0f;
        private float endTime = 1f;
        private bool createInOutAnimation = false;
        private bool singleKeyframe = false;
        private float singleTime = 0f;
        private float singleValue = 100f;

        [MenuItem("Tools/data_unknown/Blendshape Animation Creator")]
        public static void ShowWindow()
        {
            GetWindow<BlendshapeAnimationCreator>("Blendshape Animation Creator");
        }

        private void OnGUI()
        {
            GUILayout.Label("Blendshape Animation Creator", EditorStyles.boldLabel);
            EditorGUILayout.Space();

            EditorGUILayout.HelpBox(
                "This tool creates animations for blendshapes on multiple objects. " +
                "Add objects with SkinnedMeshRenderer, select which blendshapes to animate, " +
                "and configure the animation values and timing.",
                MessageType.Info);

            EditorGUILayout.Space();

            // Animation Clip Selection
            AnimationClip newClip = (AnimationClip)EditorGUILayout.ObjectField(
                "Animation Clip",
                targetClip,
                typeof(AnimationClip),
                false);

            if (newClip != targetClip)
            {
                targetClip = newClip;
            }

            EditorGUILayout.Space();

            // Object List
            GUILayout.Label("Target Objects (SkinnedMeshRenderer):", EditorStyles.boldLabel);

            objectScrollPosition = EditorGUILayout.BeginScrollView(objectScrollPosition, GUILayout.Height(150));

            for (int i = 0; i < targetObjects.Count; i++)
            {
                EditorGUILayout.BeginHorizontal();
                targetObjects[i] = (SkinnedMeshRenderer)EditorGUILayout.ObjectField(
                    $"Object {i + 1}",
                    targetObjects[i],
                    typeof(SkinnedMeshRenderer),
                    true);

                if (GUILayout.Button("X", GUILayout.Width(25)))
                {
                    targetObjects.RemoveAt(i);
                    RefreshBlendshapes();
                    i--;
                }
                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.EndScrollView();

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Add Object"))
            {
                targetObjects.Add(null);
            }
            if (GUILayout.Button("Clear All"))
            {
                targetObjects.Clear();
                RefreshBlendshapes();
            }
            if (GUILayout.Button("Refresh Blendshapes"))
            {
                RefreshBlendshapes();
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space();

            // Animation Settings
            GUILayout.Label("Animation Settings:", EditorStyles.boldLabel);

            singleKeyframe = EditorGUILayout.Toggle("Single Keyframe", singleKeyframe);

            if (singleKeyframe)
            {
                EditorGUILayout.HelpBox("Creates a single keyframe at a specific time with a fixed value.", MessageType.None);
                singleTime = EditorGUILayout.FloatField("Time", singleTime);
                singleValue = EditorGUILayout.FloatField("Value", singleValue);
            }
            else
            {
                startValue = EditorGUILayout.FloatField("Start Value", startValue);
                endValue = EditorGUILayout.FloatField("End Value", endValue);

                EditorGUILayout.Space();

                startTime = EditorGUILayout.FloatField("Start Time", startTime);
                endTime = EditorGUILayout.FloatField("End Time", endTime);

                EditorGUILayout.Space();

                createInOutAnimation = EditorGUILayout.Toggle("In/Out Animation", createInOutAnimation);
                EditorGUILayout.HelpBox(
                    createInOutAnimation
                        ? "Will create animation: Start Value → End Value → Start Value"
                        : "Will create animation: Start Value → End Value",
                    MessageType.None);
            }

            EditorGUILayout.Space();

            // Blendshape Selection
            if (availableBlendshapes.Count > 0)
            {
                GUILayout.Label("Select Blendshapes to Animate:", EditorStyles.boldLabel);

                // Search bar
                EditorGUILayout.BeginHorizontal();
                GUILayout.Label("Search:", GUILayout.Width(50));
                blendshapeSearchFilter = EditorGUILayout.TextField(blendshapeSearchFilter);
                if (GUILayout.Button("Clear", GUILayout.Width(50)))
                {
                    blendshapeSearchFilter = "";
                }
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.Space();

                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Select All"))
                {
                    foreach (var key in blendshapeSelection.Keys.ToList())
                    {
                        blendshapeSelection[key] = true;
                    }
                }
                if (GUILayout.Button("Select None"))
                {
                    foreach (var key in blendshapeSelection.Keys.ToList())
                    {
                        blendshapeSelection[key] = false;
                    }
                }
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.Space();

                // Filter blendshapes based on search
                var filteredBlendshapes = availableBlendshapes;
                if (!string.IsNullOrEmpty(blendshapeSearchFilter))
                {
                    filteredBlendshapes = availableBlendshapes
                        .Where(b => b.IndexOf(blendshapeSearchFilter, System.StringComparison.OrdinalIgnoreCase) >= 0)
                        .ToList();
                }

                scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition, GUILayout.Height(200));
                foreach (var blendshape in filteredBlendshapes)
                {
                    if (!blendshapeSelection.ContainsKey(blendshape))
                    {
                        blendshapeSelection[blendshape] = false;
                    }
                    blendshapeSelection[blendshape] = EditorGUILayout.ToggleLeft(blendshape, blendshapeSelection[blendshape]);
                }
                EditorGUILayout.EndScrollView();
            }
            else if (targetObjects.Any(o => o != null))
            {
                EditorGUILayout.HelpBox("No blendshapes found on the specified objects.", MessageType.Warning);
            }

            EditorGUILayout.Space();

            // Create Animation Button
            GUI.enabled = targetClip != null &&
                         targetObjects.Any(o => o != null) &&
                         blendshapeSelection.Any(b => b.Value);

            if (GUILayout.Button("Create Animation", GUILayout.Height(30)))
            {
                CreateAnimation();
            }

            GUI.enabled = true;
        }

        private void RefreshBlendshapes()
        {
            availableBlendshapes.Clear();
            blendshapeSelection.Clear();

            if (targetObjects == null || !targetObjects.Any(o => o != null))
                return;

            HashSet<string> uniqueBlendshapes = new HashSet<string>();

            foreach (var obj in targetObjects.Where(o => o != null))
            {
                Mesh mesh = obj.sharedMesh;
                if (mesh == null) continue;

                int blendshapeCount = mesh.blendShapeCount;
                Debug.Log($"[Blendshape Animation Creator] Found {blendshapeCount} blendshapes on {obj.name}");

                for (int i = 0; i < blendshapeCount; i++)
                {
                    string blendshapeName = mesh.GetBlendShapeName(i);
                    uniqueBlendshapes.Add(blendshapeName);
                }
            }

            availableBlendshapes = uniqueBlendshapes.ToList();

            foreach (var blendshape in availableBlendshapes)
            {
                blendshapeSelection[blendshape] = false;
            }

            Debug.Log($"[Blendshape Animation Creator] Total unique blendshapes: {availableBlendshapes.Count}");
        }

        private void CreateAnimation()
        {
            if (targetClip == null)
            {
                EditorUtility.DisplayDialog("Error", "No animation clip selected.", "OK");
                return;
            }

            if (!targetObjects.Any(o => o != null))
            {
                EditorUtility.DisplayDialog("Error", "No target objects specified.", "OK");
                return;
            }

            Debug.Log($"[Blendshape Animation Creator] Starting animation creation for {targetObjects.Count(o => o != null)} objects");

            int createdCount = 0;
            Undo.RecordObject(targetClip, "Create Blendshape Animation");

            // Get selected blendshapes
            var selectedBlendshapes = blendshapeSelection.Where(b => b.Value).Select(b => b.Key).ToList();

            if (selectedBlendshapes.Count == 0)
            {
                EditorUtility.DisplayDialog("Error", "No blendshapes selected.", "OK");
                return;
            }

            // For each object
            foreach (var obj in targetObjects.Where(o => o != null))
            {
                Mesh mesh = obj.sharedMesh;
                if (mesh == null) continue;

                // Get the path to this object in the hierarchy
                string path = AnimationUtility.CalculateTransformPath(obj.transform, GetRootTransform(obj.transform));

                // For each selected blendshape
                foreach (var blendshapeName in selectedBlendshapes)
                {
                    // Check if this object has this blendshape
                    int blendshapeIndex = mesh.GetBlendShapeIndex(blendshapeName);
                    if (blendshapeIndex == -1) continue;

                    // Create animation curve
                    AnimationCurve curve = new AnimationCurve();

                    if (singleKeyframe)
                    {
                        // Single keyframe at specified time
                        curve.AddKey(new Keyframe(singleTime, singleValue));
                    }
                    else if (createInOutAnimation)
                    {
                        // In/Out: Start → End → Start
                        float midTime = (startTime + endTime) / 2f;
                        curve.AddKey(new Keyframe(startTime, startValue));
                        curve.AddKey(new Keyframe(midTime, endValue));
                        curve.AddKey(new Keyframe(endTime, startValue));
                    }
                    else
                    {
                        // Simple: Start → End
                        curve.AddKey(new Keyframe(startTime, startValue));
                        curve.AddKey(new Keyframe(endTime, endValue));
                    }

                    // Create binding for this blendshape
                    string propertyName = $"blendShape.{blendshapeName}";
                    EditorCurveBinding binding = EditorCurveBinding.FloatCurve(
                        path,
                        typeof(SkinnedMeshRenderer),
                        propertyName
                    );

                    // Set the curve
                    AnimationUtility.SetEditorCurve(targetClip, binding, curve);
                    createdCount++;

                    Debug.Log($"[Blendshape Animation Creator] Created animation for '{blendshapeName}' on '{path}'");
                }
            }

            EditorUtility.SetDirty(targetClip);
            AssetDatabase.SaveAssets();

            EditorUtility.DisplayDialog(
                "Success",
                $"Successfully created {createdCount} blendshape animation curve(s).",
                "OK");

            Debug.Log($"[Blendshape Animation Creator] Created {createdCount} total animation curves");
        }

        private Transform GetRootTransform(Transform child)
        {
            // Walk up the hierarchy to find the root
            // In VRChat context, we typically want the Animator component's transform
            Transform current = child;
            Transform lastWithAnimator = null;

            while (current != null)
            {
                if (current.GetComponent<Animator>() != null)
                {
                    lastWithAnimator = current;
                }
                current = current.parent;
            }

            // If we found an Animator, return that transform
            if (lastWithAnimator != null)
                return lastWithAnimator;

            // Otherwise, return the actual root
            current = child;
            while (current.parent != null)
            {
                current = current.parent;
            }
            return current;
        }
    }
}
