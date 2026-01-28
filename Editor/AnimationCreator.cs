using UnityEngine;
using UnityEditor;
using UnityEditorInternal;
using System.Collections.Generic;
using System.Linq;

namespace DataUnknown.Helper.Editor
{
    public class AnimationCreator : EditorWindow
    {
        private AnimationClip targetClip;
        private readonly List<Renderer> targetObjects = new() { null };
        private Vector2 scrollPosition;
        private Vector2 propertyScrollPosition;
        private ReorderableList rendererList;
        private readonly Dictionary<string, bool> propertySelection = new();
        private readonly Dictionary<string, ShaderPropertyType> propertyTypes = new();
        private readonly Dictionary<string, object> propertyStartValues = new();
        private readonly Dictionary<string, object> propertyEndValues = new();
        private string propertySearchFilter = "";
        private List<string> availableProperties = new();
        private float startTime = 0f;
        private float endTime = 1f;
        private bool createInOutAnimation = false;
        private bool singleKeyframe = false;
        private float singleTime = 0f;
        private int materialIndex = 0;
        private bool useFrames = true;
        private float frameRate = 60f;
        private AnimationMode animationMode = AnimationMode.ShaderProperties;
        private readonly Dictionary<string, bool> blendshapeSelection = new();
        private readonly Dictionary<string, float> blendshapeStartValues = new();
        private readonly Dictionary<string, float> blendshapeEndValues = new();
        private List<string> availableBlendshapes = new();

        private enum AnimationMode
        {
            ShaderProperties,
            Blendshapes
        }

        private enum ShaderPropertyType
        {
            Float,
            Color,
            Vector
        }

        [MenuItem("Tools/data_unknown/Animation Creator")]
        public static void ShowWindow() => GetWindow<AnimationCreator>("Animation Creator");

        private void OnEnable() => InitializeRendererList();

        private void InitializeRendererList()
        {
            rendererList = new ReorderableList(targetObjects, typeof(Renderer), false, true, true, true)
            {
                drawHeaderCallback = rect => EditorGUI.LabelField(rect, "Target Objects (Renderer)"),
                drawElementCallback = (rect, index, isActive, isFocused) =>
                {
                    rect.y += 2;
                    rect.height = EditorGUIUtility.singleLineHeight;

                    Renderer oldRenderer = targetObjects[index];
                    targetObjects[index] = (Renderer)EditorGUI.ObjectField(rect, targetObjects[index], typeof(Renderer), true);

                    // Auto-refresh when object changes
                    if (oldRenderer != targetObjects[index])
                    {
                        if (animationMode == AnimationMode.ShaderProperties)
                            RefreshShaderProperties();
                        else
                            RefreshBlendshapes();
                    }
                },
                onAddCallback = list => targetObjects.Add(null),
                onRemoveCallback = list =>
                {
                    if (list.index >= 0 && list.index < targetObjects.Count)
                    {
                        targetObjects.RemoveAt(list.index);
                        if (animationMode == AnimationMode.ShaderProperties)
                            RefreshShaderProperties();
                        else
                            RefreshBlendshapes();
                    }
                },
                elementHeight = EditorGUIUtility.singleLineHeight + 4
            };
        }

        private void OnGUI()
        {
            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);

            EditorGUILayout.HelpBox(
                "This tool creates animations for shader properties or blendshapes. " +
                "Add objects with Renderer components, select animation mode, " +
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
                targetClip = newClip;

            EditorGUILayout.Space();

            // Animation Mode
            AnimationMode prevMode = animationMode;
            animationMode = (AnimationMode)EditorGUILayout.EnumPopup("Animation Mode", animationMode);
            if (prevMode != animationMode)
                Refresh();

            EditorGUILayout.Space();

            // Material Index (only for shader properties)
            if (animationMode == AnimationMode.ShaderProperties)
            {
                var prevMaterialIndex = materialIndex;
                materialIndex = EditorGUILayout.IntField("Material Index", materialIndex);

                if (materialIndex < 0)
                    materialIndex = 0;
                if (prevMaterialIndex != materialIndex)
                {
                    RefreshShaderProperties();
                }

                EditorGUILayout.HelpBox(
                    "Material slot index to animate (0 = first material). Most objects use index 0.",
                    MessageType.None);

                EditorGUILayout.Space();
            }

            // Object List
            if (rendererList == null)
                InitializeRendererList();

            rendererList.DoLayoutList();

            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button("Clear All"))
            {
                targetObjects.Clear();
                targetObjects.Add(null);
                Refresh();
            }

            if (GUILayout.Button(animationMode == AnimationMode.ShaderProperties ? "Refresh Properties" : "Refresh Blendshapes"))
                Refresh();

            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space();

            // Animation Settings
            GUILayout.Label("Animation Settings:", EditorStyles.boldLabel);

            useFrames = EditorGUILayout.Toggle("Use Frames (not seconds)", useFrames);
            if (useFrames)
            {
                frameRate = EditorGUILayout.FloatField("Frame Rate", frameRate);
                EditorGUILayout.HelpBox($"Frame rate for time conversion. Common values: 60 (default), 30, 24", MessageType.None);
            }

            EditorGUILayout.Space();

            singleKeyframe = EditorGUILayout.Toggle("Single Keyframe", singleKeyframe);

            if (singleKeyframe)
            {
                EditorGUILayout.HelpBox("Creates a single keyframe at a specific time with a fixed value.", MessageType.None);
                if (useFrames)
                {
                    float frameValue = EditorGUILayout.FloatField("Frame", singleTime * frameRate);
                    singleTime = frameValue / frameRate;
                    EditorGUILayout.LabelField($"Time in seconds: {singleTime:F3}", EditorStyles.miniLabel);
                }
                else
                {
                    singleTime = EditorGUILayout.FloatField("Time (seconds)", singleTime);
                }
            }
            else
            {
                if (useFrames)
                {
                    float startFrame = EditorGUILayout.FloatField("Start Frame", startTime * frameRate);
                    float endFrame = EditorGUILayout.FloatField("End Frame", endTime * frameRate);
                    startTime = startFrame / frameRate;
                    endTime = endFrame / frameRate;
                    EditorGUILayout.LabelField($"Time range: {startTime:F3}s - {endTime:F3}s", EditorStyles.miniLabel);
                }
                else
                {
                    startTime = EditorGUILayout.FloatField("Start Time (seconds)", startTime);
                    endTime = EditorGUILayout.FloatField("End Time (seconds)", endTime);
                }

                EditorGUILayout.Space();

                createInOutAnimation = EditorGUILayout.Toggle("In/Out Animation", createInOutAnimation);
                EditorGUILayout.HelpBox(
                    createInOutAnimation
                        ? "Will create animation: Start Value → End Value → Start Value"
                        : "Will create animation: Start Value → End Value",
                    MessageType.None);
            }

            EditorGUILayout.Space();

            // Shader Property / Blendshape Selection
            var itemsList = animationMode == AnimationMode.ShaderProperties ? availableProperties : availableBlendshapes;
            var selectionDict = animationMode == AnimationMode.ShaderProperties ? propertySelection : blendshapeSelection;

            if (itemsList.Count > 0)
            {
                GUILayout.Label(animationMode == AnimationMode.ShaderProperties ? "Select Shader Properties to Animate:" : "Select Blendshapes to Animate:", EditorStyles.boldLabel);

                // Search bar
                EditorGUILayout.BeginHorizontal();

                GUILayout.Label("Search:", GUILayout.Width(50));

                propertySearchFilter = EditorGUILayout.TextField(propertySearchFilter);

                if (GUILayout.Button("Clear", GUILayout.Width(50)))
                    propertySearchFilter = "";

                EditorGUILayout.EndHorizontal();

                EditorGUILayout.Space();

                // Batch selection buttons
                EditorGUILayout.BeginHorizontal();

                if (GUILayout.Button("Select All"))
                {
                    var filtered = GetFilteredItems();
                    foreach (var item in filtered)
                        selectionDict[item] = true;
                }

                if (GUILayout.Button("Deselect All"))
                {
                    var filtered = GetFilteredItems();
                    foreach (var item in filtered)
                        selectionDict[item] = false;
                }

                EditorGUILayout.EndHorizontal();

                EditorGUILayout.Space();

                // Property/Blendshape list with checkboxes and value fields
                propertyScrollPosition = EditorGUILayout.BeginScrollView(propertyScrollPosition, GUILayout.Height(300));

                var filteredItems = GetFilteredItems();

                foreach (var item in filteredItems)
                {
                    // Safety check - skip if item not in selection dictionary
                    if (!selectionDict.ContainsKey(item))
                        continue;

                    EditorGUILayout.BeginVertical("box");

                    bool isSelected = selectionDict[item];
                    bool newSelection = EditorGUILayout.ToggleLeft(item, isSelected);

                    if (newSelection != isSelected)
                    {
                        selectionDict[item] = newSelection;
                    }

                    // If selected, show value fields
                    if (newSelection && !singleKeyframe)
                    {
                        EditorGUI.indentLevel++;
                        if (animationMode == AnimationMode.ShaderProperties)
                            DrawPropertyValueFields(item);
                        else
                            DrawBlendshapeValueFields(item);
                        EditorGUI.indentLevel--;
                    }
                    else if (newSelection && singleKeyframe)
                    {
                        EditorGUI.indentLevel++;
                        if (animationMode == AnimationMode.ShaderProperties)
                            DrawPropertySingleValueField(item);
                        else
                            DrawBlendshapeSingleValueField(item);
                        EditorGUI.indentLevel--;
                    }

                    EditorGUILayout.EndVertical();
                }

                EditorGUILayout.EndScrollView();

                EditorGUILayout.Space();

                int selectedCount = selectionDict.Count(p => p.Value);
                GUILayout.Label($"Selected: {selectedCount} / {filteredItems.Count}", EditorStyles.miniLabel);
            }
            else
            {
                EditorGUILayout.HelpBox(
                    animationMode == AnimationMode.ShaderProperties
                        ? "Add objects with materials to see available shader properties."
                        : "Add objects with SkinnedMeshRenderer to see available blendshapes.",
                    MessageType.Info);
            }

            EditorGUILayout.Space();

            // Create button
            bool hasSelection = animationMode == AnimationMode.ShaderProperties
                ? propertySelection.Any(p => p.Value)
                : blendshapeSelection.Any(p => p.Value);

            GUI.enabled = targetClip != null &&
                         targetObjects.Any(o => o != null) &&
                         hasSelection;

            if (GUILayout.Button("Create Animation", GUILayout.Height(30)))
                CreateAnimation();

            GUI.enabled = true;

            EditorGUILayout.EndScrollView();
        }

        private void DrawPropertyValueFields(string propertyName)
        {
            if (!propertyTypes.ContainsKey(propertyName))
            {
                EditorGUILayout.HelpBox($"Property '{propertyName}' type not found.", MessageType.Warning);
                return;
            }

            ShaderPropertyType type = propertyTypes[propertyName];

            switch (type)
            {
                case ShaderPropertyType.Float:
                    float startFloat = propertyStartValues.ContainsKey(propertyName) ? (float)propertyStartValues[propertyName] : 0f;
                    float endFloat = propertyEndValues.ContainsKey(propertyName) ? (float)propertyEndValues[propertyName] : 1f;

                    propertyStartValues[propertyName] = EditorGUILayout.FloatField("Start Value", startFloat);
                    propertyEndValues[propertyName] = EditorGUILayout.FloatField("End Value", endFloat);
                    break;

                case ShaderPropertyType.Color:
                    Color startColor = propertyStartValues.ContainsKey(propertyName) ? (Color)propertyStartValues[propertyName] : Color.white;
                    Color endColor = propertyEndValues.ContainsKey(propertyName) ? (Color)propertyEndValues[propertyName] : Color.black;

                    propertyStartValues[propertyName] = EditorGUILayout.ColorField("Start Color", startColor);
                    propertyEndValues[propertyName] = EditorGUILayout.ColorField("End Color", endColor);
                    break;

                case ShaderPropertyType.Vector:
                    Vector4 startVector = propertyStartValues.ContainsKey(propertyName) ? (Vector4)propertyStartValues[propertyName] : Vector4.zero;
                    Vector4 endVector = propertyEndValues.ContainsKey(propertyName) ? (Vector4)propertyEndValues[propertyName] : Vector4.one;

                    propertyStartValues[propertyName] = EditorGUILayout.Vector4Field("Start Vector", startVector);
                    propertyEndValues[propertyName] = EditorGUILayout.Vector4Field("End Vector", endVector);
                    break;
            }
        }

        private void DrawPropertySingleValueField(string propertyName)
        {
            if (!propertyTypes.ContainsKey(propertyName))
            {
                EditorGUILayout.HelpBox($"Property '{propertyName}' type not found.", MessageType.Warning);
                return;
            }

            ShaderPropertyType type = propertyTypes[propertyName];

            switch (type)
            {
                case ShaderPropertyType.Float:
                    float floatVal = propertyStartValues.ContainsKey(propertyName) ? (float)propertyStartValues[propertyName] : 0f;
                    propertyStartValues[propertyName] = EditorGUILayout.FloatField("Value", floatVal);
                    break;

                case ShaderPropertyType.Color:
                    Color colorVal = propertyStartValues.ContainsKey(propertyName) ? (Color)propertyStartValues[propertyName] : Color.white;
                    propertyStartValues[propertyName] = EditorGUILayout.ColorField("Color", colorVal);
                    break;

                case ShaderPropertyType.Vector:
                    Vector4 vectorVal = propertyStartValues.ContainsKey(propertyName) ? (Vector4)propertyStartValues[propertyName] : Vector4.zero;
                    propertyStartValues[propertyName] = EditorGUILayout.Vector4Field("Vector", vectorVal);
                    break;
            }
        }

        private List<string> GetFilteredItems()
        {
            var sourceList = animationMode == AnimationMode.ShaderProperties ? availableProperties : availableBlendshapes;

            if (string.IsNullOrEmpty(propertySearchFilter))
                return sourceList;

            return sourceList
                .Where(p => p.ToLower().Contains(propertySearchFilter.ToLower()))
                .ToList();
        }

        private void DrawBlendshapeValueFields(string blendshapeName)
        {
            float startValue = blendshapeStartValues.ContainsKey(blendshapeName) ? blendshapeStartValues[blendshapeName] : 0f;
            float endValue = blendshapeEndValues.ContainsKey(blendshapeName) ? blendshapeEndValues[blendshapeName] : 100f;

            blendshapeStartValues[blendshapeName] = EditorGUILayout.Slider("Start Value", startValue, 0f, 100f);
            blendshapeEndValues[blendshapeName] = EditorGUILayout.Slider("End Value", endValue, 0f, 100f);
        }

        private void DrawBlendshapeSingleValueField(string blendshapeName)
        {
            float value = blendshapeStartValues.ContainsKey(blendshapeName) ? blendshapeStartValues[blendshapeName] : 0f;
            blendshapeStartValues[blendshapeName] = EditorGUILayout.Slider("Value", value, 0f, 100f);
        }

        private void Refresh()
        {
            if (animationMode == AnimationMode.ShaderProperties)
                RefreshShaderProperties();
            else
                RefreshBlendshapes();
        }

        private void RefreshShaderProperties()
        {
            availableProperties.Clear();
            propertySelection.Clear();
            propertyTypes.Clear();

            if (targetObjects == null || !targetObjects.Any(o => o != null))
                return;

            HashSet<string> uniqueProperties = new();

            foreach (var obj in targetObjects.Where(o => o != null))
            {
                Material[] materials = obj.sharedMaterials;
                if (materials == null || materials.Length == 0) continue;

                if (materialIndex >= materials.Length)
                {
                    Debug.LogWarning($"[Shader Animation Creator] Material index {materialIndex} out of range for {obj.name}");
                    continue;
                }

                Material material = materials[materialIndex];
                if (material == null || material.shader == null) continue;

                Shader shader = material.shader;
                int propertyCount = ShaderUtil.GetPropertyCount(shader);

                Debug.Log($"[Shader Animation Creator] Found {propertyCount} properties on {obj.name}'s material ({material.name})");

                for (int i = 0; i < propertyCount; i++)
                {
                    string propertyName = ShaderUtil.GetPropertyName(shader, i);
                    ShaderUtil.ShaderPropertyType propertyType = ShaderUtil.GetPropertyType(shader, i);

                    // Only include animatable properties
                    ShaderPropertyType? mappedType = null;

                    switch (propertyType)
                    {
                        case ShaderUtil.ShaderPropertyType.Float:
                        case ShaderUtil.ShaderPropertyType.Range:
                            mappedType = ShaderPropertyType.Float;
                            break;
                        case ShaderUtil.ShaderPropertyType.Color:
                            mappedType = ShaderPropertyType.Color;
                            break;
                        case ShaderUtil.ShaderPropertyType.Vector:
                            mappedType = ShaderPropertyType.Vector;
                            break;
                    }

                    if (mappedType.HasValue && uniqueProperties.Add(propertyName))
                    {
                        propertyTypes[propertyName] = mappedType.Value;

                        // Initialize default values from the first material
                        if (!propertyStartValues.ContainsKey(propertyName))
                        {
                            switch (mappedType.Value)
                            {
                                case ShaderPropertyType.Float:
                                    float floatValue = material.GetFloat(propertyName);
                                    propertyStartValues[propertyName] = floatValue;
                                    propertyEndValues[propertyName] = floatValue;
                                    break;
                                case ShaderPropertyType.Color:
                                    Color colorValue = material.GetColor(propertyName);
                                    propertyStartValues[propertyName] = colorValue;
                                    propertyEndValues[propertyName] = colorValue;
                                    break;
                                case ShaderPropertyType.Vector:
                                    Vector4 vectorValue = material.GetVector(propertyName);
                                    propertyStartValues[propertyName] = vectorValue;
                                    propertyEndValues[propertyName] = vectorValue;
                                    break;
                            }
                        }
                    }
                }
            }

            availableProperties = uniqueProperties.ToList();
            availableProperties.Sort();

            foreach (var property in availableProperties)
                propertySelection[property] = false;

            Debug.Log($"[Shader Animation Creator] Total unique animatable properties: {availableProperties.Count}");
        }

        private void RefreshBlendshapes()
        {
            availableBlendshapes.Clear();
            blendshapeSelection.Clear();

            if (targetObjects == null || !targetObjects.Any(o => o != null))
                return;

            HashSet<string> uniqueBlendshapes = new();

            foreach (var obj in targetObjects.Where(o => o != null))
            {
                if (obj is not SkinnedMeshRenderer skinnedMesh)
                {
                    Debug.LogWarning($"[Shader Animation Creator] {obj.name} is not a SkinnedMeshRenderer");
                    continue;
                }

                Mesh mesh = skinnedMesh.sharedMesh;
                if (mesh == null) continue;

                int blendshapeCount = mesh.blendShapeCount;
                Debug.Log($"[Shader Animation Creator] Found {blendshapeCount} blendshapes on {obj.name}");

                for (int i = 0; i < blendshapeCount; i++)
                {
                    string blendshapeName = mesh.GetBlendShapeName(i);

                    if (uniqueBlendshapes.Add(blendshapeName))
                    {
                        // Initialize default values from the current mesh
                        if (!blendshapeStartValues.ContainsKey(blendshapeName))
                        {
                            float currentValue = skinnedMesh.GetBlendShapeWeight(i);
                            blendshapeStartValues[blendshapeName] = currentValue;
                            blendshapeEndValues[blendshapeName] = currentValue;
                        }
                    }
                }
            }

            availableBlendshapes = uniqueBlendshapes.ToList();

            foreach (var blendshape in availableBlendshapes)
                blendshapeSelection[blendshape] = false;

            Debug.Log($"[Shader Animation Creator] Total unique blendshapes: {availableBlendshapes.Count}");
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

            if (animationMode == AnimationMode.ShaderProperties)
                CreateShaderAnimation();
            else
                CreateBlendshapeAnimation();
        }

        private void CreateShaderAnimation()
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

            Debug.Log($"[Shader Animation Creator] Starting animation creation for {targetObjects.Count(o => o != null)} objects");

            int createdCount = 0;
            Undo.RecordObject(targetClip, "Create Shader Animation");

            // Get selected properties
            var selectedProperties = propertySelection.Where(p => p.Value).Select(p => p.Key).ToList();

            if (selectedProperties.Count == 0)
            {
                EditorUtility.DisplayDialog("Error", "No shader properties selected.", "OK");
                return;
            }

            // For each object
            foreach (var obj in targetObjects.Where(o => o != null))
            {
                Material[] materials = obj.sharedMaterials;
                if (materials == null || materials.Length == 0) continue;

                if (materialIndex >= materials.Length)
                {
                    Debug.LogWarning($"[Shader Animation Creator] Material index {materialIndex} out of range for {obj.name}");
                    continue;
                }

                Material material = materials[materialIndex];
                if (material == null || material.shader == null) continue;

                // Get the path to this object in the hierarchy
                string path = AnimationUtility.CalculateTransformPath(obj.transform, GetRootTransform(obj.transform));

                // For each selected property
                foreach (var propertyName in selectedProperties)
                {
                    // Check if this material has this property
                    if (!material.HasProperty(propertyName)) continue;

                    ShaderPropertyType propertyType = propertyTypes[propertyName];

                    switch (propertyType)
                    {
                        case ShaderPropertyType.Float:
                            CreateFloatAnimation(path, propertyName, obj);
                            createdCount++;
                            break;

                        case ShaderPropertyType.Color:
                            createdCount += CreateColorAnimation(path, propertyName, obj);
                            break;

                        case ShaderPropertyType.Vector:
                            createdCount += CreateVectorAnimation(path, propertyName, obj);
                            break;
                    }

                    Debug.Log($"[Shader Animation Creator] Created animation for '{propertyName}' on '{path}'");
                }
            }

            EditorUtility.SetDirty(targetClip);
            AssetDatabase.SaveAssets();

            EditorUtility.DisplayDialog(
                "Success",
                $"Successfully created {createdCount} shader animation curve(s).",
                "OK");

            Debug.Log($"[Shader Animation Creator] Created {createdCount} total animation curves");
        }

        private void CreateBlendshapeAnimation()
        {
            Debug.Log($"[Shader Animation Creator] Starting blendshape animation creation for {targetObjects.Count(o => o != null)} objects");

            int createdCount = 0;
            Undo.RecordObject(targetClip, "Create Blendshape Animation");

            // Get selected blendshapes
            var selectedBlendshapes = blendshapeSelection.Where(p => p.Value).Select(p => p.Key).ToList();

            if (selectedBlendshapes.Count == 0)
            {
                EditorUtility.DisplayDialog("Error", "No blendshapes selected.", "OK");
                return;
            }

            // For each object
            foreach (var obj in targetObjects.Where(o => o != null))
            {
                if (obj is not SkinnedMeshRenderer skinnedMesh)
                {
                    Debug.LogWarning($"[Shader Animation Creator] {obj.name} is not a SkinnedMeshRenderer");
                    continue;
                }

                Mesh mesh = skinnedMesh.sharedMesh;
                if (mesh == null) continue;

                // Get the path to this object in the hierarchy
                string path = AnimationUtility.CalculateTransformPath(obj.transform, GetRootTransform(obj.transform));

                // For each selected blendshape
                foreach (var blendshapeName in selectedBlendshapes)
                {
                    // Find the blendshape index
                    int blendshapeIndex = -1;
                    for (int i = 0; i < mesh.blendShapeCount; i++)
                    {
                        if (mesh.GetBlendShapeName(i) == blendshapeName)
                        {
                            blendshapeIndex = i;
                            break;
                        }
                    }

                    if (blendshapeIndex == -1)
                    {
                        Debug.LogWarning($"[Shader Animation Creator] Blendshape '{blendshapeName}' not found on {obj.name}");
                        continue;
                    }

                    AnimationCurve curve = new();

                    if (singleKeyframe)
                    {
                        float value = blendshapeStartValues[blendshapeName];
                        curve.AddKey(new Keyframe(singleTime, value));
                    }
                    else
                    {
                        float startValue = blendshapeStartValues[blendshapeName];
                        float endValue = blendshapeEndValues[blendshapeName];

                        if (createInOutAnimation)
                        {
                            float midTime = (startTime + endTime) / 2f;
                            curve.AddKey(new Keyframe(startTime, startValue));
                            curve.AddKey(new Keyframe(midTime, endValue));
                            curve.AddKey(new Keyframe(endTime, startValue));
                        }
                        else
                        {
                            curve.AddKey(new Keyframe(startTime, startValue));
                            curve.AddKey(new Keyframe(endTime, endValue));
                        }
                    }

                    EditorCurveBinding binding = EditorCurveBinding.FloatCurve(
                        path,
                        typeof(SkinnedMeshRenderer),
                        $"blendShape.{blendshapeName}"
                    );

                    AnimationUtility.SetEditorCurve(targetClip, binding, curve);
                    createdCount++;

                    Debug.Log($"[Shader Animation Creator] Created animation for blendshape '{blendshapeName}' on '{path}'");
                }
            }

            EditorUtility.SetDirty(targetClip);
            AssetDatabase.SaveAssets();

            EditorUtility.DisplayDialog(
                "Success",
                $"Successfully created {createdCount} blendshape animation curve(s).",
                "OK");

            Debug.Log($"[Shader Animation Creator] Created {createdCount} total blendshape animation curves");
        }

        private void CreateFloatAnimation(string path, string propertyName, Renderer renderer)
        {
            AnimationCurve curve = new();

            if (singleKeyframe)
            {
                float value = (float)propertyStartValues[propertyName];
                curve.AddKey(new Keyframe(singleTime, value));
            }
            else
            {
                float startValue = (float)propertyStartValues[propertyName];
                float endValue = (float)propertyEndValues[propertyName];

                if (createInOutAnimation)
                {
                    float midTime = (startTime + endTime) / 2f;
                    curve.AddKey(new Keyframe(startTime, startValue));
                    curve.AddKey(new Keyframe(midTime, endValue));
                    curve.AddKey(new Keyframe(endTime, startValue));
                }
                else
                {
                    curve.AddKey(new Keyframe(startTime, startValue));
                    curve.AddKey(new Keyframe(endTime, endValue));
                }
            }

            EditorCurveBinding binding = EditorCurveBinding.FloatCurve(
                path,
                renderer.GetType(),
                $"material.{propertyName}"
            );

            AnimationUtility.SetEditorCurve(targetClip, binding, curve);
        }

        private int CreateColorAnimation(string path, string propertyName, Renderer renderer)
        {
            Color startColor = (Color)propertyStartValues[propertyName];
            Color endColor = singleKeyframe ? startColor : (Color)propertyEndValues[propertyName];

            string[] components = { "r", "g", "b", "a" };
            float[] startComponents = { startColor.r, startColor.g, startColor.b, startColor.a };
            float[] endComponents = { endColor.r, endColor.g, endColor.b, endColor.a };

            for (int i = 0; i < 4; i++)
            {
                AnimationCurve curve = new();

                if (singleKeyframe)
                {
                    curve.AddKey(new Keyframe(singleTime, startComponents[i]));
                }
                else if (createInOutAnimation)
                {
                    float midTime = (startTime + endTime) / 2f;
                    curve.AddKey(new Keyframe(startTime, startComponents[i]));
                    curve.AddKey(new Keyframe(midTime, endComponents[i]));
                    curve.AddKey(new Keyframe(endTime, startComponents[i]));
                }
                else
                {
                    curve.AddKey(new Keyframe(startTime, startComponents[i]));
                    curve.AddKey(new Keyframe(endTime, endComponents[i]));
                }

                EditorCurveBinding binding = EditorCurveBinding.FloatCurve(
                    path,
                    renderer.GetType(),
                    $"material.{propertyName}.{components[i]}"
                );

                AnimationUtility.SetEditorCurve(targetClip, binding, curve);
            }

            return 4; // 4 curves for RGBA
        }

        private int CreateVectorAnimation(string path, string propertyName, Renderer renderer)
        {
            Vector4 startVector = (Vector4)propertyStartValues[propertyName];
            Vector4 endVector = singleKeyframe ? startVector : (Vector4)propertyEndValues[propertyName];

            string[] components = { "x", "y", "z", "w" };
            float[] startComponents = { startVector.x, startVector.y, startVector.z, startVector.w };
            float[] endComponents = { endVector.x, endVector.y, endVector.z, endVector.w };

            for (int i = 0; i < 4; i++)
            {
                AnimationCurve curve = new();

                if (singleKeyframe)
                {
                    curve.AddKey(new Keyframe(singleTime, startComponents[i]));
                }
                else if (createInOutAnimation)
                {
                    float midTime = (startTime + endTime) / 2f;
                    curve.AddKey(new Keyframe(startTime, startComponents[i]));
                    curve.AddKey(new Keyframe(midTime, endComponents[i]));
                    curve.AddKey(new Keyframe(endTime, startComponents[i]));
                }
                else
                {
                    curve.AddKey(new Keyframe(startTime, startComponents[i]));
                    curve.AddKey(new Keyframe(endTime, endComponents[i]));
                }

                EditorCurveBinding binding = EditorCurveBinding.FloatCurve(
                    path,
                    renderer.GetType(),
                    $"material.{propertyName}.{components[i]}"
                );

                AnimationUtility.SetEditorCurve(targetClip, binding, curve);
            }

            return 4; // 4 curves for XYZW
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
                    lastWithAnimator = current;
                current = current.parent;
            }

            // If we found an Animator, return that transform
            if (lastWithAnimator != null)
                return lastWithAnimator;

            // Otherwise, return the actual root
            current = child;
            while (current.parent != null)
                current = current.parent;

            return current;
        }
    }
}
