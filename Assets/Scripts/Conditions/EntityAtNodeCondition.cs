/// <summary>
/// 指定エンティティが指定ノードにいるか。
/// </summary>
public sealed class EntityAtNodeCondition : ICondition
{
    public EntityId EntityId { get; }
    public NodeId NodeId { get; }

    public EntityAtNodeCondition(EntityId entityId, NodeId nodeId)
    {
        EntityId = entityId;
        NodeId = nodeId;
    }

    public bool Evaluate(WorldState world, ScenarioRuntimeState runtime)
    {
        if (world?.States == null) return false;
        if (!world.States.TryGetValue(EntityId, out var state))
            return false;
        return state.CurrentNode.Value == NodeId.Value;
    }
}
