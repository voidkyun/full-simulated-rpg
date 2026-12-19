using System.Collections.Generic;

namespace Demo
{
/// <summary>
/// Issue #40: 市場の口論イベントをリッチ条件で発火させるシナリオ（MarketArgumentScenario v1）。デモ用に demo/ に配置（Issue #41）。
/// ステップ列の登録は ScenarioDefinition の StepBuilder 参照（MarketArgumentScenarioStepBuilder アセット）で行う。
/// </summary>
public static class MarketArgumentScenario
{
    public const string ScenarioKey = "market_argument";

    public const int GirlId = 0;
    public const int OfficialId = 1;

    // 発火時刻（現実時間ベース）。8:01:40～8:21:40（約20分）。
    public static readonly long StartTick = Constances.TimeOfDayToTick(8, 1, 40);
    public static readonly long EndTick = Constances.TimeOfDayToTick(8, 21, 40);
    public const int MinWitnessCount = 3;
    public const float ChanceProbability = 0.7f;
    public const string ChanceStreamKey = "market_argument";
    public const string FlagArgumentTriggered = "argumentTriggered";
    public const string ArgumentPayload = "市場の口論";
    public const long WitnessIntentExpiresDeltaTick = 30 * 60;
    public const int WitnessIntentPriority = 10;

    public static List<ScenarioStep> BuildSteps()
    {
        int marketNode = DemoConstances.IslandNodeId.Market;
        var trigger = new AllOfCondition(new List<ICondition>
        {
            new TickBetweenCondition(StartTick, EndTick),
            new EntityAtNodeCondition(new EntityId(GirlId), new NodeId(marketNode)),
            new EntityAtNodeCondition(new EntityId(OfficialId), new NodeId(marketNode)),
            new EntitiesAtNodeCountCondition(new NodeId(marketNode), ComparisonKind.GreaterOrEqual, MinWitnessCount),
            new ScenarioFlagIsFalseCondition(FlagArgumentTriggered),
            new ChanceCondition(ChanceProbability, ChanceStreamKey)
        });

        var actions = new List<IScenarioAction>
        {
            new InjectWorldEventAction(
                WorldEventType.ArgumentStarted,
                GirlId,
                OfficialId,
                marketNode,
                ArgumentPayload),
            new SetFlagAction(FlagArgumentTriggered),
            new GiveIntentToEntitiesAtNodeAction(
                marketNode,
                new GiveIntentToEntitiesAtNodeAction.IntentTemplate
                {
                    Goal = GoalType.Investigate,
                    TargetNodeId = marketNode,
                    Priority = WitnessIntentPriority,
                    ExpiresDeltaTick = WitnessIntentExpiresDeltaTick
                },
                new List<int> { GirlId, OfficialId })
        };

        var step = new ScenarioStep("Fire", trigger, actions, ScenarioStep.Complete);
        return new List<ScenarioStep> { step };
    }
}
}
