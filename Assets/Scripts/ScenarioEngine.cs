using System;
using System.Collections.Generic;

/// <summary>
/// 条件評価の結果1件（デバッグUI用）。
/// </summary>
public struct ConditionEvalResult
{
    public string Label;
    public bool Result;
}

/// <summary>
/// シナリオを「条件→実行→遷移」で進めるエンジン。OnTick で WorldState 内の各 ScenarioRuntimeState を更新する。
/// </summary>
public class ScenarioEngine
{
    /// <summary>シナリオキー → ステップ列。</summary>
    readonly Dictionary<string, List<ScenarioStep>> _stepsByKey = new Dictionary<string, List<ScenarioStep>>();

    /// <summary>
    /// シナリオを登録する。
    /// </summary>
    /// <param name="scenarioKey">WorldState.Scenarios のキーと一致させる識別子。</param>
    /// <param name="steps">ステップの並び。NextStepIndex でインデックスを指定する。</param>
    public void RegisterScenario(string scenarioKey, List<ScenarioStep> steps)
    {
        _stepsByKey[scenarioKey ?? ""] = steps ?? new List<ScenarioStep>();
    }

    /// <summary>
    /// 1 tick ごとに呼ぶ。各 ScenarioRuntimeState について現在ステップの trigger を評価し、
    /// 成立していれば actions を実行して currentStepIndex / stepEnteredTick を更新する。
    /// 同 tick 内では 1 シナリオあたり 1 回までしか発火しない（LastFiredTick で制御）。
    /// </summary>
    public void OnTick(WorldState world)
    {
        if (world?.Scenarios == null)
            return;

        long tick = world.ClockTick;

        foreach (var kv in world.Scenarios)
        {
            var scenarioKey = kv.Key;
            var runtime = kv.Value;
            if (runtime == null)
                continue;

            if (!_stepsByKey.TryGetValue(scenarioKey, out var steps) || steps == null || steps.Count == 0)
                continue;

            int currentIndex = runtime.CurrentStepIndex;
            if (currentIndex < 0 || currentIndex >= steps.Count)
                continue;

            if (runtime.LastFiredTick == tick)
                continue;

            var step = steps[currentIndex];
            if (step?.Trigger == null)
                continue;

            if (!step.Trigger.Evaluate(world, runtime))
                continue;

            if (step.Actions != null)
            {
                foreach (var action in step.Actions)
                    action?.Execute(world, runtime);
            }

            runtime.LastFiredTick = tick;
            runtime.CurrentStepIndex = step.NextStepIndex;
            runtime.StepEnteredTick = (int)tick;
        }
    }

    /// <summary>
    /// 指定シナリオの現在ステップのトリガー条件を評価し、各条件の結果を返す。デバッグUI用。
    /// </summary>
    public List<ConditionEvalResult> GetConditionEvaluationDetails(WorldState world, string scenarioKey)
    {
        var list = new List<ConditionEvalResult>();
        if (world?.Scenarios == null || string.IsNullOrEmpty(scenarioKey))
            return list;
        if (!world.Scenarios.TryGetValue(scenarioKey, out var runtime) || runtime == null)
            return list;
        if (!_stepsByKey.TryGetValue(scenarioKey, out var steps) || steps == null || steps.Count == 0)
            return list;
        int idx = runtime.CurrentStepIndex;
        if (idx < 0 || idx >= steps.Count)
            return list;
        var step = steps[idx];
        if (step?.Trigger == null)
            return list;

        var trigger = step.Trigger;
        if (trigger is AllOfCondition allOf)
        {
            var conditions = allOf.Conditions;
            for (int i = 0; i < conditions.Count; i++)
            {
                var c = conditions[i];
                string label = BuildConditionLabel(c, i);
                bool result = c != null && c.Evaluate(world, runtime);
                list.Add(new ConditionEvalResult { Label = label, Result = result });
            }
        }
        else
        {
            bool result = trigger.Evaluate(world, runtime);
            string label = BuildConditionLabel(trigger, -1);
            list.Add(new ConditionEvalResult { Label = label, Result = result });
        }
        return list;
    }

    static string BuildConditionLabel(ICondition condition, int index)
    {
        if (condition == null)
            return index >= 0 ? "null(" + index + ")" : "null";

        string prefix = condition.GetType().Name;
        if (index >= 0)
            prefix += "(" + index + ")";

        if (condition is TimeBetweenCondition timeBetween)
        {
            string start = Constances.MinuteOfDayToTimeString(timeBetween.StartMin);
            string end = Constances.MinuteOfDayToTimeString(timeBetween.EndMin);
            return prefix + " [" + start + " - " + end + ")";
        }

        if (condition is TickBetweenCondition tickBetween)
        {
            string start = Constances.TickToTimeString(tickBetween.StartTick);
            string end = Constances.TickToTimeString(tickBetween.EndTick);
            return prefix + " [" + start + " - " + end + ")";
        }

        return prefix;
    }
}
