using System.Collections.Generic;

/// <summary>
/// すべての子条件が true のとき true。
/// </summary>
public sealed class AllOfCondition : ICondition
{
    public IReadOnlyList<ICondition> Conditions { get; }

    public AllOfCondition(IReadOnlyList<ICondition> conditions)
    {
        Conditions = conditions ?? new List<ICondition>();
    }

    public bool Evaluate(WorldState world, ScenarioRuntimeState runtime)
    {
        foreach (var c in Conditions)
        {
            if (c == null || !c.Evaluate(world, runtime))
                return false;
        }
        return true;
    }
}
