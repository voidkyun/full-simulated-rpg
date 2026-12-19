/// <summary>
/// シナリオ条件。WorldState と ScenarioRuntimeState のみから評価し、副作用を持たない純粋関数として扱う。
/// </summary>
public interface ICondition
{
    /// <summary>
    /// 条件を評価する。同 seed で同じ結果になるよう、WorldState を書き換えない。
    /// </summary>
    bool Evaluate(WorldState world, ScenarioRuntimeState runtime);
}
