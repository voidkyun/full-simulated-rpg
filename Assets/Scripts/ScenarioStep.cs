using System.Collections.Generic;

/// <summary>
/// シナリオの 1 ステップ。条件成立時にアクションを実行し、次のステップへ遷移する。
/// </summary>
public class ScenarioStep
{
    /// <summary>ステップ名（デバッグ・識別用）。</summary>
    public string Name;

    /// <summary>成立時にアクションを実行する条件。</summary>
    public ICondition Trigger;

    /// <summary>Trigger が true のときに実行するアクション列。</summary>
    public List<IScenarioAction> Actions;

    /// <summary>遷移先ステップインデックス。−1 のときはシナリオ完了。</summary>
    public int NextStepIndex;

    /// <summary>
    /// 1 ステップのみのシナリオ用。NextStepIndex に <see cref="Complete"/> を指定するとシナリオ完了となる。
    /// </summary>
    public const int Complete = -1;

    public ScenarioStep() { }

    public ScenarioStep(string name, ICondition trigger, List<IScenarioAction> actions, int nextStepIndex)
    {
        Name = name ?? "";
        Trigger = trigger;
        Actions = actions ?? new List<IScenarioAction>();
        NextStepIndex = nextStepIndex;
    }
}
