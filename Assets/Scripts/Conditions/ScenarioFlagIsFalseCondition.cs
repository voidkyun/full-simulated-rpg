/// <summary>
/// シナリオフラグが立っていない（未設定）か。
/// </summary>
public sealed class ScenarioFlagIsFalseCondition : ICondition
{
    public string FlagName { get; }

    public ScenarioFlagIsFalseCondition(string flagName)
    {
        FlagName = flagName ?? "";
    }

    public bool Evaluate(WorldState world, ScenarioRuntimeState runtime)
    {
        if (runtime?.Flags == null) return true;
        return !runtime.Flags.Contains(FlagName);
    }
}
