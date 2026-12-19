using System.Linq;

/// <summary>
/// 指定ノードにいるエンティティ数が comparison と value を満たすか。
/// </summary>
public sealed class EntitiesAtNodeCountCondition : ICondition
{
    public NodeId NodeId { get; }
    public ComparisonKind Comparison { get; }
    public int Value { get; }

    public EntitiesAtNodeCountCondition(NodeId nodeId, ComparisonKind comparison, int value)
    {
        NodeId = nodeId;
        Comparison = comparison;
        Value = value;
    }

    public bool Evaluate(WorldState world, ScenarioRuntimeState runtime)
    {
        if (world?.States == null) return false;
        int count = world.States.Count(kv => kv.Value.CurrentNode.Value == NodeId.Value);
        switch (Comparison)
        {
            case ComparisonKind.Equal: return count == Value;
            case ComparisonKind.NotEqual: return count != Value;
            case ComparisonKind.LessThan: return count < Value;
            case ComparisonKind.LessOrEqual: return count <= Value;
            case ComparisonKind.GreaterThan: return count > Value;
            case ComparisonKind.GreaterOrEqual: return count >= Value;
            default: return false;
        }
    }
}
