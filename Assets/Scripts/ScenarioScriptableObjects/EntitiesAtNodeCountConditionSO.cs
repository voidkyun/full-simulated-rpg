using System.Linq;
using UnityEngine;

/// <summary>
/// 指定ノードにいるエンティティ数が比較条件を満たすか（アセット定義、Issue #57）。
/// </summary>
[CreateAssetMenu(fileName = "EntitiesAtNodeCountCondition", menuName = "Sim/Conditions/EntitiesAtNodeCountCondition", order = 2)]
public class EntitiesAtNodeCountConditionSO : ConditionBase
{
    [SerializeField] int _nodeId;
    [SerializeField] ComparisonKind _comparison = ComparisonKind.GreaterOrEqual;
    [SerializeField] int _value = 3;

    public override bool Evaluate(WorldState world, ScenarioRuntimeState runtime)
    {
        if (world?.States == null) return false;
        int count = world.States.Count(kv => kv.Value.CurrentNode.Value == _nodeId);
        switch (_comparison)
        {
            case ComparisonKind.Equal: return count == _value;
            case ComparisonKind.NotEqual: return count != _value;
            case ComparisonKind.LessThan: return count < _value;
            case ComparisonKind.LessOrEqual: return count <= _value;
            case ComparisonKind.GreaterThan: return count > _value;
            case ComparisonKind.GreaterOrEqual: return count >= _value;
            default: return false;
        }
    }
}
