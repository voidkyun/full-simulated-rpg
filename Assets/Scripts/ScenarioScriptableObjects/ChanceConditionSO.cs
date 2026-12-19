using UnityEngine;

/// <summary>
/// 確率判定。RNG ストリームで決定的に評価（アセット定義、Issue #57）。
/// </summary>
[CreateAssetMenu(fileName = "ChanceCondition", menuName = "Sim/Conditions/ChanceCondition", order = 4)]
public class ChanceConditionSO : ConditionBase
{
    [Tooltip("当選確率（0～1）。")]
    [Range(0f, 1f)]
    [SerializeField] float _probability = 0.7f;
    [Tooltip("RNG ストリーム識別子。シナリオごとに一意にすると再現しやすい。")]
    [SerializeField] string _rngStreamKey = "";

    public override bool Evaluate(WorldState world, ScenarioRuntimeState runtime)
    {
        if (world == null) return false;
        float p = Mathf.Clamp01(_probability);
        double roll = RngState.NextDoubleFromStream(
            world.RngState.Seed,
            _rngStreamKey ?? "",
            runtime?.ScenarioKey ?? "",
            runtime?.CurrentStepIndex ?? 0);
        return roll < (double)p;
    }
}
