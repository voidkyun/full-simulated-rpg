using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// シーン名フォルダ規約（Issue #59）の Editor 補助。
/// - SceneBootstrap の Inspector で、割り当てた ScenePackage が規約パスか検証して表示する。
/// - メニュー「Simulation > Create Scene Package Structure」で、現在シーン用のフォルダと ScenePackage を生成する。
/// </summary>
[CustomEditor(typeof(SceneBootstrap))]
public class ScenePackageFolderConventionEditor : Editor
{
    const string ConventionPrefix = "Assets/Scenes/";

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        var bootstrap = (SceneBootstrap)target;
        var packageProp = serializedObject.FindProperty("_scenePackage");
        if (packageProp == null || packageProp.objectReferenceValue == null)
            return;

        var package = packageProp.objectReferenceValue as ScenePackage;
        if (package == null)
            return;

        var path = AssetDatabase.GetAssetPath(package);
        if (string.IsNullOrEmpty(path))
            return;

        var scene = EditorSceneManager.GetActiveScene();
        var sceneName = scene.name;
        if (string.IsNullOrEmpty(sceneName))
        {
            EditorGUILayout.HelpBox("シーンが保存されていません。規約チェックはスキップします。", MessageType.None);
            return;
        }

        var expectedFolder = ConventionPrefix + sceneName + "/";
        var expectedPath = expectedFolder + "ScenePackage.asset";
        if (!path.StartsWith(expectedFolder, System.StringComparison.OrdinalIgnoreCase))
        {
            EditorGUILayout.HelpBox(
                $"規約: ScenePackage はシーン名フォルダ直下に配置してください。\n期待: {expectedPath}\n現在: {path}",
                MessageType.Warning);
        }
        else if (!path.Equals(expectedPath, System.StringComparison.OrdinalIgnoreCase))
        {
            EditorGUILayout.HelpBox(
                $"推奨: 直下の ScenePackage.asset を指定すると分かりやすいです。\n推奨パス: {expectedPath}",
                MessageType.Info);
        }
    }
}

/// <summary>
/// 現在開いているシーン名で、規約に沿ったフォルダと ScenePackage を生成する（Issue #59）。
/// </summary>
public static class CreateScenePackageStructure
{
    const string MenuName = "Simulation/Create Scene Package Structure";
    const string ScenesRoot = "Assets/Scenes";

    [MenuItem(MenuName)]
    public static void Execute()
    {
        var scene = EditorSceneManager.GetActiveScene();
        var sceneName = scene.name;
        if (string.IsNullOrEmpty(sceneName))
        {
            Debug.LogError("Create Scene Package Structure: シーンに名前がありません。シーンを保存してから実行してください。");
            return;
        }

        var sceneFolder = ScenesRoot + "/" + sceneName;
        EnsureFolder(ScenesRoot, sceneName);
        EnsureFolder(sceneFolder, "Map");
        EnsureFolder(sceneFolder, "Entities");
        EnsureFolder(sceneFolder, "Scenarios");
        EnsureFolder(sceneFolder, "Visuals");

        var packagePath = sceneFolder + "/ScenePackage.asset";
        var existing = AssetDatabase.LoadAssetAtPath<ScenePackage>(packagePath);
        if (existing != null)
        {
            Debug.Log($"Create Scene Package Structure: 既に存在します。{packagePath}");
            Selection.activeObject = existing;
            EditorGUIUtility.PingObject(existing);
            return;
        }

        var package = ScriptableObject.CreateInstance<ScenePackage>();
        AssetDatabase.CreateAsset(package, packagePath);
        AssetDatabase.SaveAssets();
        Selection.activeObject = package;
        EditorGUIUtility.PingObject(package);
        Debug.Log($"Create Scene Package Structure: {sceneFolder} に ScenePackage.asset とサブフォルダ（Map, Entities, Scenarios, Visuals）を作成しました。SceneBootstrap でこの ScenePackage を指定してください。");
    }

    static void EnsureFolder(string parentPath, string newFolderName)
    {
        var path = parentPath + "/" + newFolderName;
        if (AssetDatabase.IsValidFolder(path))
            return;
        var parent = parentPath;
        var name = newFolderName;
        var lastSlash = parentPath.LastIndexOf('/');
        if (lastSlash >= 0 && !AssetDatabase.IsValidFolder(parentPath))
        {
            var upper = parentPath.Substring(0, lastSlash);
            var part = parentPath.Substring(lastSlash + 1);
            EnsureFolder(upper, part);
        }
        AssetDatabase.CreateFolder(parentPath, newFolderName);
    }
}
