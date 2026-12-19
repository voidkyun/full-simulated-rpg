/// <summary>
/// 現在の ClockTick が [startTick, endTick) の範囲にあるか。
/// </summary>
public sealed class TickBetweenCondition : ICondition
{
    public long StartTick { get; }
    public long EndTick { get; }

    public TickBetweenCondition(long startTick, long endTick)
    {
        StartTick = startTick;
        EndTick = endTick;
    }

    public bool Evaluate(WorldState world, ScenarioRuntimeState runtime)
    {
        if (world == null) return false;
        long t = world.ClockTick;
        return t >= StartTick && t < EndTick;
    }
}
