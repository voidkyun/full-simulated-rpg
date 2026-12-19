using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// シナリオの 1 ステップをアセットで定義する。ConditionBase と ActionBase の参照で構成（Issue #57）。
/// </summary>
[CreateAssetMenu(fileName = "ScenarioStepDefinition", menuName = "Sim/ScenarioStepDefinition", order = 4)]
public class ScenarioStepDefinition : ScriptableObject
{
    [Tooltip("ステップ名（デバッグ・識別用）。")]
    [SerializeField] string _name = "Step";
    [Tooltip("成立時にアクションを実行する条件。AllOfConditionSO で複数条件をまとめられる。")]
    [SerializeField] ConditionBase _trigger;
    [Tooltip("Trigger が true のときに実行するアクション列。")]
    [SerializeField] List<ActionBase> _actions = new List<ActionBase>();
    [Tooltip("遷移先ステップインデックス。−1 でシナリオ完了。")]
    [SerializeField] int _nextStepIndex = ScenarioStep.Complete;

    /// <summary>このステップ定義から ScenarioStep を生成する。</summary>
    public ScenarioStep ToScenarioStep()
    {
        var actions = _actions != null ? new List<IScenarioAction>(_actions) : new List<IScenarioAction>();
        return new ScenarioStep(_name ?? "", _trigger, actions, _nextStepIndex);
    }
}
