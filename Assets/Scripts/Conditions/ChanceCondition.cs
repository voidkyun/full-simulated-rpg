using System;

/// <summary>
/// 確率判定。WorldState の RNG（RngState）から streamKey で決定的に値を取り、副作用なしで評価する。
/// 同 seed で同じ結果になる（シナリオ専用 streamKey 推奨）。乱数生成は RngState.NextDoubleFromStream に一元化。
/// </summary>
public sealed class ChanceCondition : ICondition
{
    /// <summary>当選確率（0～1）。この値以下なら true。</summary>
    public float Probability { get; }
    /// <summary>RNG ストリーム識別子。シナリオごと・条件ごとに一意にすると再現しやすい。</summary>
    public string RngStreamKey { get; }

    public ChanceCondition(float probability, string rngStreamKey)
    {
        Probability = Math.Max(0f, Math.Min(1f, probability));
        RngStreamKey = rngStreamKey ?? "";
    }

    public bool Evaluate(WorldState world, ScenarioRuntimeState runtime)
    {
        if (world == null) return false;
        double roll = RngState.NextDoubleFromStream(
            world.RngState.Seed,
            RngStreamKey,
            runtime?.ScenarioKey ?? "",
            runtime?.CurrentStepIndex ?? 0);
        return roll < (double)Probability;
    }
}
