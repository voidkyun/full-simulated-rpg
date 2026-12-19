using UnityEngine;

/// <summary>
/// 指定エンティティが指定ノードにいるか（アセット定義、Issue #57）。
/// </summary>
[CreateAssetMenu(fileName = "EntityAtNodeCondition", menuName = "Sim/Conditions/EntityAtNodeCondition", order = 1)]
public class EntityAtNodeConditionSO : ConditionBase
{
    [SerializeField] int _entityId;
    [SerializeField] int _nodeId;

    public override bool Evaluate(WorldState world, ScenarioRuntimeState runtime)
    {
        if (world?.States == null) return false;
        var eid = new EntityId(_entityId);
        if (!world.States.TryGetValue(eid, out var state))
            return false;
        return state.CurrentNode.Value == _nodeId;
    }
}
