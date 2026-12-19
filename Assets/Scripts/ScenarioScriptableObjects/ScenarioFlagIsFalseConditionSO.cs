using UnityEngine;

/// <summary>
/// シナリオフラグが立っていない（未設定）か（アセット定義、Issue #57）。
/// </summary>
[CreateAssetMenu(fileName = "ScenarioFlagIsFalseCondition", menuName = "Sim/Conditions/ScenarioFlagIsFalseCondition", order = 3)]
public class ScenarioFlagIsFalseConditionSO : ConditionBase
{
    [SerializeField] string _flagName = "";

    public override bool Evaluate(WorldState world, ScenarioRuntimeState runtime)
    {
        if (runtime?.Flags == null) return true;
        return !runtime.Flags.Contains(_flagName ?? "");
    }
}
