using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ゲーム開始時に WorldState を生成し、WorldClock に Tick を登録する。
/// EntityViewManager に同じ WorldState を渡すことで、シムと見た目を接続する。
/// イベント発火は ScenarioEngine 経由で行い、登録は demo/ 等のシーン側で行う。
/// </summary>
public class GameRunner : MonoBehaviour
{
    [SerializeField] EntityViewManager _entityViewManager;
    [SerializeField] int _rngSeed = 12345;

    WorldState _worldState;
    ScenarioEngine _scenarioEngine;
    bool _initializedFromPackage;

    /// <summary>現在の WorldState（読み取り専用）。</summary>
    public WorldState WorldState => _worldState;

    /// <summary>シナリオエンジン（デバッグUI等から参照）。</summary>
    public ScenarioEngine ScenarioEngine => _scenarioEngine;

    /// <summary>シード（demo が WorldState 生成時に参照）。</summary>
    public int RngSeed => _rngSeed;

    /// <summary>ScenePackage 経由で Initialize 済みか。</summary>
    public bool IsInitializedFromPackage => _initializedFromPackage;

    void Awake()
    {
        _scenarioEngine = new ScenarioEngine();
        _worldState = null;
    }

    /// <summary>WorldState を外部（demo 等）から設定する。EntityViewManager にも渡す。</summary>
    public void SetWorldState(WorldState world)
    {
        _worldState = world;
        if (_entityViewManager != null)
        {
            _entityViewManager.WorldState = _worldState;
            _entityViewManager.SpawnViewsFromWorldState();
        }
    }

    void Start()
    {
        if (_worldState == null)
            return;
        if (WorldClock.Instance != null)
            _worldState.WorldClock = WorldClock.Instance;
        if (_scenarioEngine != null)
            _worldState.OnTickCallback = (w, tick) => _scenarioEngine.OnTick(w);

        if (Object.FindFirstObjectByType<SimLogView>() == null)
        {
            var logGo = new GameObject("SimLogView");
            logGo.AddComponent<SimLogView>();
        }
        if (Object.FindFirstObjectByType<ScenarioDebugView>() == null)
        {
            var debugGo = new GameObject("ScenarioDebugView");
            debugGo.AddComponent<ScenarioDebugView>();
        }
    }

    void OnDestroy()
    {
        if (_worldState != null)
        {
            _worldState.OnTickCallback = null;
            _worldState.WorldClock = null;
        }
    }

    /// <summary>シナリオを登録する。demo 等のシーン側から呼ぶ。</summary>
    public void RegisterScenario(string scenarioKey, List<ScenarioStep> steps)
    {
        _scenarioEngine?.RegisterScenario(scenarioKey, steps);
    }

    /// <summary>
    /// ScenePackage から初期化する入口。Map の適用・SimSettings の反映・EntityView 用 Prefab の設定まで行う。
    /// WorldState の生成と SetWorldState、RegisterScenario は呼び出し側で行う。
    /// </summary>
    /// <param name="package">検証済みの ScenePackage。null の場合は何もしない。</param>
    /// <returns>package が有効で初期化を行った場合 true。</returns>
    public bool InitializeFromScenePackage(ScenePackage package)
    {
        if (package == null)
            return false;
        if (!package.Validate())
            return false;

        if (package.MapDefinition != null)
            package.MapDefinition.ApplyToMap();

        if (WorldClock.Instance != null && package.SimSettings != null)
            WorldClock.Instance.SetSimSettings(package.SimSettings);

        if (_entityViewManager != null && package.EntityVisualDefinitions != null && package.EntityVisualDefinitions.Count > 0)
            _entityViewManager.SetVisualDefinitions(package.EntityVisualDefinitions);

        return true;
    }

    /// <summary>
    /// ScenePackage を渡してゲームを初期化する。Map・SimSettings・EntityView・WorldState・シナリオ登録を一括で行う（Issue #56）。
    /// </summary>
    /// <param name="package">参照する ScenePackage。null の場合はエラーログのみ。</param>
    /// <returns>初期化に成功した場合 true。</returns>
    public bool Initialize(ScenePackage package)
    {
        if (package == null)
        {
            Debug.LogError("GameRunner.Initialize: ScenePackage が未設定です。");
            return false;
        }
        if (!package.Validate())
            return false;
        if (!InitializeFromScenePackage(package))
            return false;

        var world = CreateWorldStateFromPackage(package, _rngSeed);
        SetWorldState(world);

        foreach (var scenarioDef in package.ScenarioDefinitions)
        {
            if (scenarioDef == null)
                continue;
            var key = scenarioDef.ScenarioKey;
            if (string.IsNullOrEmpty(key))
                continue;
            var steps = scenarioDef.BuildSteps();
            if (steps != null && steps.Count > 0)
            {
                RegisterScenario(key, steps);
                world.Scenarios[key] = new ScenarioRuntimeState(key, 0, 0);
            }
        }

        _initializedFromPackage = true;
        return true;
    }

    /// <summary>
    /// ScenePackage の EntitySetDefinition 等から WorldState を構築する。
    /// </summary>
    static WorldState CreateWorldStateFromPackage(ScenePackage package, int rngSeed)
    {
        var world = new WorldState { RngState = new RngState(rngSeed) };

        if (package.ScheduleSet != null && package.ScheduleSet.Schedules != null)
        {
            foreach (var s in package.ScheduleSet.Schedules)
            {
                if (s != null && !string.IsNullOrEmpty(s.Name))
                    world.Schedules[s.Name] = s;
            }
        }

        var defs = package.EntitySetDefinition?.Definitions;
        if (defs != null)
        {
            for (int i = 0; i < defs.Length; i++)
            {
                var def = defs[i];
                if (def == null)
                    continue;
                if (string.IsNullOrEmpty(def.ScheduleRef))
                {
                    Debug.LogError($"GameRunner: EntitySetDefinition のエンティティ [{i}] に ScheduleRef が設定されていません。スケジュールへのリレーションを指定してください。");
                }
                else if (!world.Schedules.ContainsKey(def.ScheduleRef))
                {
                    Debug.LogError($"GameRunner: エンティティ [{i}] の ScheduleRef '{def.ScheduleRef}' が WorldState.Schedules に存在しません。ScheduleSetDefinition に該当スケジュールを登録してください。");
                }

                var eid = new EntityId(i);
                world.Defs[eid] = def;
                var state = new EntityState(
                    def.HomeNode,
                    null,
                    new ActivityStateData(ActivityType.Idle, 0));
                state.ScheduleRef = def.ScheduleRef ?? "";
                world.States[eid] = state;
            }
        }

        var propagation = package.MapDefinition?.PropagationNodeIds;
        if (propagation != null && propagation.Count > 0)
        {
            var arr = new int[propagation.Count];
            for (int i = 0; i < arr.Length; i++)
                arr[i] = propagation[i];
            world.PropagationNodeIds = arr;
        }
        return world;
    }
}
