using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 1シーンを構成するデータの塊。Map・Entity・見た目・シナリオ・Sim 設定を一括で参照する。
/// 1つのアセット参照でシーン再生に必要な構成要素をすべて辿れるようにする（Issue #55）。
/// 完全自動ロードは行わず、Addressables 等へ移行しやすい設計とする。
/// </summary>
[CreateAssetMenu(fileName = "ScenePackage", menuName = "Sim/ScenePackage", order = 10)]
public class ScenePackage : ScriptableObject
{
    [Header("必須参照")]
    [SerializeField] MapDefinition _mapDefinition;
    [SerializeField] EntitySetDefinition _entitySetDefinition;
    [SerializeField] EntityVisualDefinition[] _entityVisualDefinitions = System.Array.Empty<EntityVisualDefinition>();
    [SerializeField] ScenarioDefinition[] _scenarioDefinitions = System.Array.Empty<ScenarioDefinition>();
    [SerializeField] SimSettings _simSettings;
    [Header("オプション（未設定時は demo のデフォルトにフォールバック）")]
    [Tooltip("WorldState.Schedules に登録するスケジュール群。未設定の場合は default のみコードから設定される。")]
    [SerializeField] ScheduleSetDefinition _scheduleSet;

    /// <summary>マップ定義。</summary>
    public MapDefinition MapDefinition => _mapDefinition;

    /// <summary>エンティティ定義群。</summary>
    public EntitySetDefinition EntitySetDefinition => _entitySetDefinition;

    /// <summary>エンティティ見た目定義群（Prefab 等）。</summary>
    public IReadOnlyList<EntityVisualDefinition> EntityVisualDefinitions =>
        _entityVisualDefinitions ?? System.Array.Empty<EntityVisualDefinition>();

    /// <summary>シナリオ定義群。</summary>
    public IReadOnlyList<ScenarioDefinition> ScenarioDefinitions =>
        _scenarioDefinitions ?? System.Array.Empty<ScenarioDefinition>();

    /// <summary>シミュレーション設定。</summary>
    public SimSettings SimSettings => _simSettings;

    /// <summary>スケジュール定義群。未設定時は null（GameRunner が default をコードから設定）。</summary>
    public ScheduleSetDefinition ScheduleSet => _scheduleSet;

    /// <summary>
    /// 必須参照がすべて設定されているか検証し、不足があればログに明示する。
    /// </summary>
    /// <returns>すべて揃っていれば true。</returns>
    public bool Validate()
    {
        var ok = true;
        if (_mapDefinition == null)
        {
            Debug.LogError($"ScenePackage '{name}': {nameof(MapDefinition)} が未設定です。");
            ok = false;
        }
        if (_entitySetDefinition == null)
        {
            Debug.LogError($"ScenePackage '{name}': {nameof(EntitySetDefinition)} が未設定です。");
            ok = false;
        }
        if (_entityVisualDefinitions == null || _entityVisualDefinitions.Length == 0)
        {
            Debug.LogError($"ScenePackage '{name}': {nameof(EntityVisualDefinitions)} が未設定または0件です。");
            ok = false;
        }
        if (_scenarioDefinitions == null || _scenarioDefinitions.Length == 0)
        {
            Debug.LogError($"ScenePackage '{name}': {nameof(ScenarioDefinitions)} が未設定または0件です。");
            ok = false;
        }
        if (_simSettings == null)
        {
            Debug.LogError($"ScenePackage '{name}': {nameof(SimSettings)} が未設定です。");
            ok = false;
        }
        return ok;
    }
}
