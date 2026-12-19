using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// すべての子条件が true のとき true（アセット定義、Issue #57）。
/// </summary>
[CreateAssetMenu(fileName = "AllOfCondition", menuName = "Sim/Conditions/AllOfCondition", order = 10)]
public class AllOfConditionSO : ConditionBase
{
    [SerializeField] List<ConditionBase> _conditions = new List<ConditionBase>();

    public override bool Evaluate(WorldState world, ScenarioRuntimeState runtime)
    {
        if (_conditions == null) return true;
        foreach (var c in _conditions)
        {
            if (c == null || !c.Evaluate(world, runtime))
                return false;
        }
        return true;
    }
}
