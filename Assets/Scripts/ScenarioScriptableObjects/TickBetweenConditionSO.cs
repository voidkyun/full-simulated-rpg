using UnityEngine;

/// <summary>
/// 現在の ClockTick が [startTick, endTick) の範囲にあるか（アセット定義、Issue #57）。
/// </summary>
[CreateAssetMenu(fileName = "TickBetweenCondition", menuName = "Sim/Conditions/TickBetweenCondition", order = 0)]
public class TickBetweenConditionSO : ConditionBase
{
    [Tooltip("開始 tick（この値以上で成立）。")]
    [SerializeField] long _startTick;
    [Tooltip("終了 tick（この値未満で成立）。")]
    [SerializeField] long _endTick;

    public override bool Evaluate(WorldState world, ScenarioRuntimeState runtime)
    {
        if (world == null) return false;
        long t = world.ClockTick;
        return t >= _startTick && t < _endTick;
    }
}
