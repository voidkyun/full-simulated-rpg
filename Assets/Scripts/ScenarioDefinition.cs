using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// シナリオの識別情報とステップ列を保持するアセット。
/// シナリオキーは WorldState.Scenarios および ScenarioEngine の登録と一致させる。
/// ステップ列は StepBuilder アセット、または ScenarioStepDefinition のリストで表現する（Issue #57）。
/// </summary>
[CreateAssetMenu(fileName = "ScenarioDefinition", menuName = "Sim/ScenarioDefinition", order = 3)]
public class ScenarioDefinition : ScriptableObject
{
    [Tooltip("WorldState.Scenarios および RegisterScenario のキーと一致させる識別子。")]
    [SerializeField] string _scenarioKey = "";
    [Tooltip("このシナリオのステップ列を返すビルダーアセット。未設定かつアセットステップも空の場合は登録されない。")]
    [SerializeField] UnityEngine.Object _stepBuilder;
    [Tooltip("アセットで構成したステップ列。1 件以上ある場合は StepBuilder より優先され、アセットのみでシナリオを再現する。")]
    [SerializeField] List<ScenarioStepDefinition> _assetSteps = new List<ScenarioStepDefinition>();

    /// <summary>シナリオ識別キー。</summary>
    public string ScenarioKey => _scenarioKey ?? "";

    /// <summary>ステップ列ビルダー。未設定または型不一致の場合は null。</summary>
    public IScenarioStepBuilder StepBuilder => _stepBuilder as IScenarioStepBuilder;

    /// <summary>
    /// ステップ列を返す。アセットステップが 1 件以上あればそこから構築、なければ StepBuilder から取得。
    /// </summary>
    public List<ScenarioStep> BuildSteps()
    {
        if (_assetSteps != null && _assetSteps.Count > 0)
        {
            var list = new List<ScenarioStep>();
            foreach (var stepDef in _assetSteps)
            {
                if (stepDef != null)
                    list.Add(stepDef.ToScenarioStep());
            }
            return list;
        }
        return StepBuilder?.BuildSteps();
    }
}
