using System.Reflection;
using UnityEngine;
using UnityEngine.AI;
using UnityEditor;
using UnityEditor.SceneManagement;
using Unity.AI.Navigation;

namespace Demo
{
/// <summary>
/// デモ用サンプルシーンの ScenePackage・関連アセット・シーン自体を生成・更新する（Issue #60）。
/// メニュー Simulation > Setup Sample Scene Package で実行。sample_scene.unity が無ければ作成し、SceneBootstrap に ScenePackage を割り当てる。
/// </summary>
public static class DemoScenePackageSetup
{
    const string MenuName = "Simulation/Setup Sample Scene Package";
    const string SceneDir = "Assets/Scenes/sample_scene";
    const string ScenePath = "Assets/Scenes/sample_scene.unity";
    const string MapDefPath = SceneDir + "/Map/MapDefinition.asset";
    const string EntitySetPath = SceneDir + "/Entities/EntitySetDefinition.asset";
    const string ScheduleSetPath = SceneDir + "/Entities/ScheduleSetDefinition.asset";
    const string ScenePackagePath = SceneDir + "/ScenePackage.asset";
    const string ScenarioDefPath = SceneDir + "/ScenarioDefinition_MarketArgument.asset";
    const string StepBuilderPath = SceneDir + "/MarketArgumentScenarioStepBuilder.asset";
    const string EntityVisualPath = SceneDir + "/DefaultEntityVisual.asset";
    const string SimSettingsPath = "Assets/Generated/SimSettings.asset";

    [MenuItem(MenuName)]
    public static void Setup()
    {
        EnsureSceneFolders();
        var mapDef = LoadOrCreate<MapDefinition>(MapDefPath, () => ScriptableObject.CreateInstance<MapDefinition>());
        var entitySet = LoadOrCreate<EntitySetDefinition>(EntitySetPath, () => ScriptableObject.CreateInstance<EntitySetDefinition>());
        var scheduleSet = LoadOrCreate<ScheduleSetDefinition>(ScheduleSetPath, () => ScriptableObject.CreateInstance<ScheduleSetDefinition>());

        FillMapDefinition(mapDef);
        FillEntitySetDefinition(entitySet);
        FillScheduleSetDefinition(scheduleSet);

        var stepBuilder = LoadOrCreate<MarketArgumentScenarioStepBuilder>(StepBuilderPath, () => ScriptableObject.CreateInstance<MarketArgumentScenarioStepBuilder>());
        var scenarioDef = LoadOrCreate<ScenarioDefinition>(ScenarioDefPath, () => ScriptableObject.CreateInstance<ScenarioDefinition>());
        SetScenarioDefinition(scenarioDef, stepBuilder);

        var entityVisual = GetOrCreateEntityVisualDefinition(EntityVisualPath);
        var simSettings = AssetDatabase.LoadAssetAtPath<SimSettings>(SimSettingsPath);
        if (simSettings == null)
        {
            Debug.LogWarning("DemoScenePackageSetup: SimSettings がありません。Assets/Generated/SimSettings.asset を先に作成してください。");
        }

        var package = LoadOrCreate<ScenePackage>(ScenePackagePath, () => ScriptableObject.CreateInstance<ScenePackage>());
        SetScenePackage(package, mapDef, entitySet, scheduleSet, scenarioDef, entityVisual, simSettings);

        AssetDatabase.SaveAssets();
        CreateOrUpdateSampleScene(package, simSettings);
        AssetDatabase.Refresh();

        Debug.Log("DemoScenePackageSetup: ScenePackage・関連アセット・sample_scene を更新しました。sample_scene を開いて再生できます。");
    }

    static void EnsureSceneFolders()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
            AssetDatabase.CreateFolder("Assets", "Scenes");
        if (!AssetDatabase.IsValidFolder(SceneDir))
        {
            AssetDatabase.CreateFolder("Assets/Scenes", "sample_scene");
        }
        if (!AssetDatabase.IsValidFolder(SceneDir + "/Map"))
            AssetDatabase.CreateFolder(SceneDir, "Map");
        if (!AssetDatabase.IsValidFolder(SceneDir + "/Entities"))
            AssetDatabase.CreateFolder(SceneDir, "Entities");
    }

    static T LoadOrCreate<T>(string path, System.Func<T> create) where T : Object
    {
        var existing = AssetDatabase.LoadAssetAtPath<T>(path);
        if (existing != null)
            return existing;
        var asset = create();
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }

    static void FillMapDefinition(MapDefinition mapDef)
    {
        var so = new SerializedObject(mapDef);
        var nodesProp = so.FindProperty("_nodes");
        var edgesProp = so.FindProperty("_edges");
        var propagationProp = so.FindProperty("_propagationNodeIds");

        nodesProp.arraySize = DemoConstances.IslandGraph.Nodes.Count;
        for (int i = 0; i < DemoConstances.IslandGraph.Nodes.Count; i++)
        {
            var n = DemoConstances.IslandGraph.Nodes[i];
            var elem = nodesProp.GetArrayElementAtIndex(i);
            elem.FindPropertyRelative("Id").intValue = n.Id;
            elem.FindPropertyRelative("Name").stringValue = n.Name ?? "";
        }

        edgesProp.arraySize = DemoConstances.IslandGraph.Edges.Count;
        for (int i = 0; i < DemoConstances.IslandGraph.Edges.Count; i++)
        {
            var e = DemoConstances.IslandGraph.Edges[i];
            var elem = edgesProp.GetArrayElementAtIndex(i);
            elem.FindPropertyRelative("From").intValue = e.From;
            elem.FindPropertyRelative("To").intValue = e.To;
            elem.FindPropertyRelative("WeightTicks").intValue = e.WeightTicks;
        }

        propagationProp.arraySize = 2;
        propagationProp.GetArrayElementAtIndex(0).intValue = DemoConstances.IslandNodeId.Tavern;
        propagationProp.GetArrayElementAtIndex(1).intValue = DemoConstances.IslandNodeId.Market;

        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(mapDef);
    }

    static void FillEntitySetDefinition(EntitySetDefinition entitySet)
    {
        var names = new[] { "住民1", "住民2", "住民3", "商人", "衛兵", "船員", "旅人", "住人A", "住人B", "住人C" };
        var roles = new[]
        {
            FactionRole.Citizen, FactionRole.Citizen, FactionRole.Citizen,
            FactionRole.Merchant, FactionRole.Guard, FactionRole.Citizen,
            FactionRole.Visitor, FactionRole.Citizen, FactionRole.Citizen, FactionRole.Citizen
        };
        var homeNodes = new[]
        {
            DemoConstances.IslandNodeId.House1, DemoConstances.IslandNodeId.House1, DemoConstances.IslandNodeId.House2,
            DemoConstances.IslandNodeId.Market, DemoConstances.IslandNodeId.Office, DemoConstances.IslandNodeId.Port,
            DemoConstances.IslandNodeId.Tavern, DemoConstances.IslandNodeId.House3, DemoConstances.IslandNodeId.House2, DemoConstances.IslandNodeId.House3
        };

        var so = new SerializedObject(entitySet);
        var defsProp = so.FindProperty("_definitions");
        if (defsProp == null)
        {
            Debug.LogError("DemoScenePackageSetup: EntitySetDefinition に _definitions が見つかりません。");
            return;
        }
        defsProp.arraySize = 10;
        for (int i = 0; i < 10; i++)
        {
            var elem = defsProp.GetArrayElementAtIndex(i);
            SetSerializedString(elem, "Name", names[i]);
            SetSerializedString(elem, "ArchetypeKey", "");
            SetSerializedEnum(elem, "FactionRole", (int)roles[i]);
            SetNodeId(elem, "HomeNode", homeNodes[i]);
            SetNodeId(elem, "WorkNode", DemoConstances.IslandNodeId.Market);
            SetNodeId(elem, "LeisureNode", DemoConstances.IslandNodeId.Tavern);
            SetSerializedString(elem, "ScheduleRef", "default");
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(entitySet);
    }

    static void SetSerializedString(SerializedProperty parent, string relativePath, string value)
    {
        var p = parent.FindPropertyRelative(relativePath);
        if (p != null) p.stringValue = value;
    }

    static void SetSerializedEnum(SerializedProperty parent, string relativePath, int enumValueIndex)
    {
        var p = parent.FindPropertyRelative(relativePath);
        if (p != null) p.enumValueIndex = enumValueIndex;
    }

    /// <summary>NodeId を SerializedProperty で設定。Value 子 → intValue → Generic 子走査の順で試す。</summary>
    static void SetNodeId(SerializedProperty parent, string nodeIdPath, int value)
    {
        var nodeProp = parent.FindPropertyRelative(nodeIdPath);
        if (nodeProp == null) return;
        var valueProp = nodeProp.FindPropertyRelative("Value");
        if (valueProp != null)
        {
            valueProp.intValue = value;
            return;
        }
        if (nodeProp.propertyType == SerializedPropertyType.Integer)
        {
            nodeProp.intValue = value;
            return;
        }
        if (nodeProp.propertyType == SerializedPropertyType.Generic && nodeProp.hasChildren)
        {
            var copy = nodeProp.Copy();
            var end = nodeProp.GetEndProperty();
            while (copy.Next(true) && !SerializedProperty.EqualContents(copy, end))
            {
                if (copy.propertyType == SerializedPropertyType.Integer)
                {
                    copy.intValue = value;
                    return;
                }
            }
        }
    }

    static void FillScheduleSetDefinition(ScheduleSetDefinition scheduleSet)
    {
        var defaultSchedule = DemoConstances.CreateDefaultSchedule();
        var so = new SerializedObject(scheduleSet);
        var schedulesProp = so.FindProperty("_schedules");
        if (schedulesProp == null)
        {
            Debug.LogError("DemoScenePackageSetup: ScheduleSetDefinition に _schedules が見つかりません。");
            return;
        }
        schedulesProp.ClearArray();
        schedulesProp.arraySize = 1;
        var s0 = schedulesProp.GetArrayElementAtIndex(0);
        var nameProp = s0.FindPropertyRelative("Name");
        if (nameProp != null)
            nameProp.stringValue = defaultSchedule.Name ?? "default";
        var entriesProp = s0.FindPropertyRelative("Entries");
        if (entriesProp == null)
        {
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(scheduleSet);
            return;
        }
        entriesProp.ClearArray();
        if (defaultSchedule.Entries != null)
        {
            foreach (var e in defaultSchedule.Entries)
            {
                entriesProp.arraySize++;
                var elem = entriesProp.GetArrayElementAtIndex(entriesProp.arraySize - 1);
                elem.FindPropertyRelative("StartTick").longValue = e.StartTick;
                elem.FindPropertyRelative("EndTick").longValue = e.EndTick;
                elem.FindPropertyRelative("Destination").enumValueIndex = (int)e.Destination;
                elem.FindPropertyRelative("NodeId").intValue = e.NodeId;
                elem.FindPropertyRelative("ActivityType").enumValueIndex = (int)e.ActivityType;
                elem.FindPropertyRelative("Priority").intValue = e.Priority;
                elem.FindPropertyRelative("CanBeInterrupted").boolValue = e.CanBeInterrupted;
            }
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(scheduleSet);
        AssetDatabase.SaveAssetIfDirty(scheduleSet);
    }

    static void SetScenarioDefinition(ScenarioDefinition scenarioDef, MarketArgumentScenarioStepBuilder stepBuilder)
    {
        var so = new SerializedObject(scenarioDef);
        so.FindProperty("_scenarioKey").stringValue = MarketArgumentScenario.ScenarioKey;
        so.FindProperty("_stepBuilder").objectReferenceValue = stepBuilder;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(scenarioDef);
    }

    static EntityVisualDefinition GetOrCreateEntityVisualDefinition(string path)
    {
        var existing = AssetDatabase.LoadAssetAtPath<EntityVisualDefinition>(path);
        if (existing != null)
            return existing;
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Generated/DefaultEntityView.prefab");
        var visual = ScriptableObject.CreateInstance<EntityVisualDefinition>();
        var so = new SerializedObject(visual);
        so.FindProperty("_prefab").objectReferenceValue = prefab;
        so.FindProperty("_archetypeKey").stringValue = "";
        so.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.CreateAsset(visual, path);
        return visual;
    }

    static void SetScenePackage(ScenePackage package, MapDefinition mapDef, EntitySetDefinition entitySet,
        ScheduleSetDefinition scheduleSet, ScenarioDefinition scenarioDef, EntityVisualDefinition entityVisual, SimSettings simSettings)
    {
        var so = new SerializedObject(package);
        so.FindProperty("_mapDefinition").objectReferenceValue = mapDef;
        so.FindProperty("_entitySetDefinition").objectReferenceValue = entitySet;
        var visualsProp = so.FindProperty("_entityVisualDefinitions");
        visualsProp.arraySize = 1;
        visualsProp.GetArrayElementAtIndex(0).objectReferenceValue = entityVisual;
        var scenariosProp = so.FindProperty("_scenarioDefinitions");
        scenariosProp.arraySize = 1;
        scenariosProp.GetArrayElementAtIndex(0).objectReferenceValue = scenarioDef;
        so.FindProperty("_simSettings").objectReferenceValue = simSettings;
        so.FindProperty("_scheduleSet").objectReferenceValue = scheduleSet;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(package);
    }

    /// <summary>sample_scene.unity が無ければ新規作成し、必要なオブジェクトを配置。常に SceneBootstrap に ScenePackage を割り当てる。</summary>
    static void CreateOrUpdateSampleScene(ScenePackage package, SimSettings simSettings)
    {
        EnsureDefaultEntityViewPrefabExists();

        var sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
        bool sceneExisted = sceneAsset != null;

        if (!sceneExisted)
        {
            var newScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BuildSampleSceneRootObjects(simSettings);
            AttachScenePackageToSceneBootstrap(GetScenePackageForAttach(package));
            if (!EditorSceneManager.SaveScene(newScene, ScenePath))
                Debug.LogError("DemoScenePackageSetup: シーンの保存に失敗しました。");
        }
        else
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            EnsureNavMeshSurfaceOnGround();
            AttachScenePackageToSceneBootstrap(GetScenePackageForAttach(package));
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }

    /// <summary>割り当て用の ScenePackage を取得。パス → FindAssets(sample_scene) → fallback の順で試す。</summary>
    static ScenePackage GetScenePackageForAttach(ScenePackage fallback)
    {
        var pkg = AssetDatabase.LoadAssetAtPath<ScenePackage>(ScenePackagePath);
        if (pkg != null) return pkg;
        var guids = AssetDatabase.FindAssets("t:ScenePackage");
        foreach (var guid in guids)
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (path != null && path.Contains("sample_scene"))
            {
                pkg = AssetDatabase.LoadAssetAtPath<ScenePackage>(path);
                if (pkg != null) return pkg;
            }
        }
        return fallback;
    }

    /// <summary>既存シーンで Ground を探し、子に NavMesh Surface が無ければ追加してベイクする。</summary>
    static void EnsureNavMeshSurfaceOnGround()
    {
        var ground = GameObject.Find("Ground");
        if (ground == null) return;
        var existing = ground.transform.Find("NavMesh Surface");
        if (existing != null) return;
        AddNavMeshSurfaceAndBake(ground);
    }

    /// <summary>現在のシーンで SceneBootstrap を探し（無ければ作成）、ScenePackage を割り当てて保存する。</summary>
    static void AttachScenePackageToSceneBootstrap(ScenePackage package)
    {
        if (package == null) return;

        var bootstrap = Object.FindFirstObjectByType<SceneBootstrap>();
        if (bootstrap == null)
        {
            var go = new GameObject("SceneBootstrap");
            bootstrap = go.AddComponent<SceneBootstrap>();
        }

        var assetToAssign = AssetDatabase.LoadAssetAtPath<ScenePackage>(ScenePackagePath) ?? package;
        var field = typeof(SceneBootstrap).GetField("_scenePackage", BindingFlags.NonPublic | BindingFlags.Instance);
        if (field != null)
        {
            Undo.RecordObject(bootstrap, "Assign ScenePackage to SceneBootstrap");
            field.SetValue(bootstrap, assetToAssign);
        }
        else
        {
            var so = new SerializedObject(bootstrap);
            so.Update();
            var prop = so.FindProperty("_scenePackage");
            if (prop != null) { prop.objectReferenceValue = assetToAssign; so.ApplyModifiedPropertiesWithoutUndo(); }
        }

        EditorUtility.SetDirty(bootstrap);
        EditorUtility.SetDirty(bootstrap.gameObject);
        var scene = bootstrap.gameObject.scene;
        if (scene.IsValid()) EditorSceneManager.MarkSceneDirty(scene);
        if (!string.IsNullOrEmpty(scene.path)) EditorSceneManager.SaveScene(scene);
    }

    static void EnsureDefaultEntityViewPrefabExists()
    {
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Generated/DefaultEntityView.prefab");
        if (existing != null) return;
        if (!AssetDatabase.IsValidFolder("Assets/Generated"))
            AssetDatabase.CreateFolder("Assets", "Generated");
        var cylinder = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        cylinder.name = "DefaultEntityView";
        cylinder.transform.position = new Vector3(0f, 1f, 0f);
        cylinder.AddComponent<NavMeshAgent>();
        cylinder.AddComponent<EntityView>();
        PrefabUtility.SaveAsPrefabAsset(cylinder, "Assets/Generated/DefaultEntityView.prefab");
        Object.DestroyImmediate(cylinder);
    }

    /// <summary>Ground の子に NavMesh Surface オブジェクトを作成し、NavMeshSurface コンポーネントをアタッチしてベイクする。</summary>
    static void AddNavMeshSurfaceAndBake(GameObject ground)
    {
        var navMeshSurfaceGo = new GameObject("NavMesh Surface");
        navMeshSurfaceGo.transform.SetParent(ground.transform, worldPositionStays: false);
        navMeshSurfaceGo.transform.localPosition = Vector3.zero;
        navMeshSurfaceGo.transform.localRotation = Quaternion.identity;
        navMeshSurfaceGo.transform.localScale = Vector3.one;
        var surface = navMeshSurfaceGo.AddComponent<NavMeshSurface>();
        surface.BuildNavMesh();
    }

    /// <summary>サンプルシーン用のルートオブジェクト（Ground, NodePositions, WorldClock, EntityViewManager, GameRunner, SceneBootstrap, SimLogView, ScenarioDebugView）を配置する。</summary>
    static void BuildSampleSceneRootObjects(SimSettings simSettings)
    {
        var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ground.name = "Ground";
        ground.transform.position = Vector3.zero;
        ground.transform.localScale = new Vector3(50f, 0.2f, 50f);
        AddNavMeshSurfaceAndBake(ground);

        const float radius = 12f;
        const int nodeCount = 8;
        var nodePositionsGo = new GameObject("NodePositions");
        var nodePositions = nodePositionsGo.AddComponent<NodePositions>();
        ApplyNodePositionsCircle(nodePositions, radius, nodeCount);

        var worldClockGo = new GameObject("WorldClock");
        var worldClock = worldClockGo.AddComponent<WorldClock>();
        if (simSettings != null)
            SetSerializedField(worldClock, "_simSettings", simSettings);

        var managerGo = new GameObject("EntityViewManager");
        var manager = managerGo.AddComponent<EntityViewManager>();
        SetSerializedField(manager, "_nodePositions", nodePositions);

        var runnerGo = new GameObject("GameRunner");
        var runner = runnerGo.AddComponent<GameRunner>();
        SetSerializedField(runner, "_entityViewManager", manager);

        var bootstrapGo = new GameObject("SceneBootstrap");
        bootstrapGo.AddComponent<SceneBootstrap>();

        var logGo = new GameObject("SimLogView");
        logGo.AddComponent<SimLogView>();

        var debugGo = new GameObject("ScenarioDebugView");
        debugGo.AddComponent<ScenarioDebugView>();
    }

    static void ApplyNodePositionsCircle(NodePositions nodePositions, float radius, int count)
    {
        var so = new SerializedObject(nodePositions);
        var entriesProp = so.FindProperty("_entries");
        if (entriesProp == null) return;
        entriesProp.ClearArray();
        for (int i = 0; i < count; i++)
        {
            float angleRad = (i / (float)count) * Mathf.PI * 2f;
            var pos = new Vector3(Mathf.Cos(angleRad) * radius, 0f, Mathf.Sin(angleRad) * radius);
            entriesProp.arraySize++;
            var elem = entriesProp.GetArrayElementAtIndex(entriesProp.arraySize - 1);
            elem.FindPropertyRelative("NodeId").intValue = i;
            elem.FindPropertyRelative("WorldPosition").vector3Value = pos;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetSerializedField(MonoBehaviour target, string fieldName, Object value)
    {
        var so = new SerializedObject(target);
        var prop = so.FindProperty(fieldName);
        if (prop != null)
        {
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
}
