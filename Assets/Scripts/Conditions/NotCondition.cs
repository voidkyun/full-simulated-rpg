/// <summary>
/// 子条件の否定。
/// </summary>
public sealed class NotCondition : ICondition
{
    public ICondition Inner { get; }

    public NotCondition(ICondition inner)
    {
        Inner = inner;
    }

    public bool Evaluate(WorldState world, ScenarioRuntimeState runtime)
    {
        return Inner == null || !Inner.Evaluate(world, runtime);
    }
}
