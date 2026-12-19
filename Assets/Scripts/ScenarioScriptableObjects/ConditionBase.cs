using UnityEngine;

/// <summary>
/// シナリオ条件の ScriptableObject 基底。アセットで条件を定義する（Issue #57）。
/// </summary>
public abstract class ConditionBase : ScriptableObject, ICondition
{
    public abstract bool Evaluate(WorldState world, ScenarioRuntimeState runtime);
}
