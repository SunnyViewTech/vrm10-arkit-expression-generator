#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UniGLTF.Extensions.VRMC_vrm;
using UniVRM10;

public class BatchCreateVRM10Expressions : EditorWindow
{
    private VRM10Object vrm10Object;
    private SkinnedMeshRenderer targetRenderer;
    private string outputFolder = "Assets/VRM10Expressions";
    private string relativePath = "";

    private static readonly string[] ARKitNames = new string[]
    {
        "eyeBlinkLeft", "eyeLookDownLeft", "eyeLookInLeft", "eyeLookOutLeft", "eyeLookUpLeft",
        "eyeSquintLeft", "eyeWideLeft",
        "eyeBlinkRight", "eyeLookDownRight", "eyeLookInRight", "eyeLookOutRight", "eyeLookUpRight",
        "eyeSquintRight", "eyeWideRight",
        "jawForward", "jawLeft", "jawRight", "jawOpen",
        "mouthClose", "mouthFunnel", "mouthPucker",
        "mouthLeft", "mouthRight",
        "mouthSmileLeft", "mouthSmileRight",
        "mouthFrownLeft", "mouthFrownRight",
        "mouthDimpleLeft", "mouthDimpleRight",
        "mouthStretchLeft", "mouthStretchRight",
        "mouthRollLower", "mouthRollUpper",
        "mouthShrugLower", "mouthShrugUpper",
        "mouthPressLeft", "mouthPressRight",
        "mouthLowerDownLeft", "mouthLowerDownRight",
        "mouthUpperUpLeft", "mouthUpperUpRight",
        "browDownLeft", "browDownRight",
        "browInnerUp",
        "browOuterUpLeft", "browOuterUpRight",
        "cheekPuff", "cheekSquintLeft", "cheekSquintRight",
        "noseSneerLeft", "noseSneerRight",
        "tongueOut"
    };

    [MenuItem("Tools/VRM10/Batch Create ARKit Expressions")]
    static void Open()
    {
        GetWindow<BatchCreateVRM10Expressions>("Batch VRM10 Expressions");
    }

    void OnGUI()
    {
        GUILayout.Label("Batch Create ARKit Custom Expressions", EditorStyles.boldLabel);
        GUILayout.Space(10);

        EditorGUI.BeginChangeCheck();

        vrm10Object = (VRM10Object)EditorGUILayout.ObjectField(
            "VRM10 Object", vrm10Object, typeof(VRM10Object), false);

        targetRenderer = (SkinnedMeshRenderer)EditorGUILayout.ObjectField(
            "Target Mesh", targetRenderer, typeof(SkinnedMeshRenderer), true);

        if (EditorGUI.EndChangeCheck())
            relativePath = DetectRelativePath();

        outputFolder = EditorGUILayout.TextField("Output Folder", outputFolder);
        relativePath = EditorGUILayout.TextField("RelativePath", relativePath);

        GUILayout.Space(5);
        EditorGUILayout.HelpBox(
            "RelativePath is auto-detected from VRM10Object.Prefab.\n" +
            "You can override it manually if needed.",
            MessageType.Info);

        if (targetRenderer != null && targetRenderer.sharedMesh != null)
        {
            var matched = FindARKitBlendShapes();
            EditorGUILayout.HelpBox(
                $"Total BlendShapes on mesh: {targetRenderer.sharedMesh.blendShapeCount}\n" +
                $"Matched ARKit: {matched.Count} / {ARKitNames.Length}",
                MessageType.Info);
        }

        GUILayout.Space(10);

        EditorGUI.BeginDisabledGroup(vrm10Object == null || targetRenderer == null);

        if (GUILayout.Button("Generate Custom Expressions", GUILayout.Height(40)))
            CreateExpressions();

        EditorGUI.EndDisabledGroup();
    }

    string DetectRelativePath()
    {
        if (vrm10Object == null || targetRenderer == null)
            return "";

        GameObject prefab = vrm10Object.Prefab;
        if (prefab == null)
            return "";

        string targetName = targetRenderer.name;

        // Search for a matching name in the prefab hierarchy
        var allTransforms = prefab.GetComponentsInChildren<Transform>(true);
        foreach (var t in allTransforms)
        {
            if (t.name == targetName && t != prefab.transform)
            {
                string path = GetRelativePath(prefab.transform, t);
                if (!string.IsNullOrEmpty(path))
                    return path;
            }
        }

        // Fallback: try from scene hierarchy
        var current = targetRenderer.transform;
        var root = current;
        while (root.parent != null)
        {
            if (root.parent.GetComponent<Vrm10Instance>() != null)
            {
                root = root.parent;
                break;
            }
            root = root.parent;
        }

        if (root != current)
            return GetRelativePath(root, current);

        return targetName;
    }

    static string GetRelativePath(Transform root, Transform child)
    {
        var parts = new List<string>();
        var current = child;
        while (current != null && current != root)
        {
            parts.Add(current.name);
            current = current.parent;
        }

        if (current != root)
            return "";

        parts.Reverse();
        return string.Join("/", parts);
    }

    Dictionary<string, int> FindARKitBlendShapes()
    {
        var result = new Dictionary<string, int>();
        var mesh = targetRenderer.sharedMesh;
        var arkitSet = new HashSet<string>(ARKitNames);

        for (int i = 0; i < mesh.blendShapeCount; i++)
        {
            string bsName = mesh.GetBlendShapeName(i);

            if (arkitSet.Contains(bsName))
            {
                result[bsName] = i;
                continue;
            }

            int dotIndex = bsName.LastIndexOf('.');
            if (dotIndex >= 0)
            {
                string suffix = bsName.Substring(dotIndex + 1);
                if (arkitSet.Contains(suffix) && !result.ContainsKey(suffix))
                    result[suffix] = i;
            }
        }

        return result;
    }

    void CreateExpressions()
    {
        if (string.IsNullOrEmpty(relativePath))
        {
            EditorUtility.DisplayDialog("Error", "Please fill in RelativePath", "OK");
            return;
        }

        var matched = FindARKitBlendShapes();
        if (matched.Count == 0)
        {
            EditorUtility.DisplayDialog("Error", "No ARKit BlendShapes matched", "OK");
            return;
        }

        GameObject prefab = vrm10Object.Prefab;

        EnsureFolder(outputFolder);

        // Phase 1: delete existing assets
        foreach (var arkitName in ARKitNames)
        {
            if (!matched.ContainsKey(arkitName))
                continue;

            string assetPath = $"{outputFolder}/{arkitName}.asset";
            if (AssetDatabase.LoadAssetAtPath<VRM10Expression>(assetPath) != null)
                AssetDatabase.DeleteAsset(assetPath);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        // Phase 2: create empty assets first, then write data via SerializedObject
        var customClips = new List<VRM10Expression>();
        int created = 0;

        foreach (var arkitName in ARKitNames)
        {
            if (!matched.TryGetValue(arkitName, out int bsIndex))
                continue;

            string assetPath = $"{outputFolder}/{arkitName}.asset";

            // Create and save an empty asset
            var expr = ScriptableObject.CreateInstance<VRM10Expression>();
            AssetDatabase.CreateAsset(expr, assetPath);

            // Write all fields via SerializedObject after asset exists on disk
            var so = new SerializedObject(expr);
            so.Update();

            // MorphTargetBindings
            var bindings = so.FindProperty("MorphTargetBindings");
            bindings.ClearArray();
            bindings.InsertArrayElementAtIndex(0);
            var elem = bindings.GetArrayElementAtIndex(0);
            elem.FindPropertyRelative("RelativePath").stringValue = relativePath;
            elem.FindPropertyRelative("Index").intValue = bsIndex;
            elem.FindPropertyRelative("Weight").floatValue = 1.0f;

            // Prefab
            var prefabProp = so.FindProperty("m_prefab");
            if (prefabProp != null && prefab != null)
                prefabProp.objectReferenceValue = prefab;

            // Override settings
            var overrideBlink = so.FindProperty("OverrideBlink");
            if (overrideBlink != null) overrideBlink.enumValueIndex = 0;
            var overrideLookAt = so.FindProperty("OverrideLookAt");
            if (overrideLookAt != null) overrideLookAt.enumValueIndex = 0;
            var overrideMouth = so.FindProperty("OverrideMouth");
            if (overrideMouth != null) overrideMouth.enumValueIndex = 0;

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(expr);

            customClips.Add(expr);
            created++;
        }

        vrm10Object.Expression.CustomClips = customClips;
        EditorUtility.SetDirty(vrm10Object);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        EditorUtility.DisplayDialog("Done",
            $"Created {created} ARKit Custom Expressions\nSaved to {outputFolder}",
            "OK");
    }

    void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        string[] parts = folder.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }
}
#endif
