using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// シナリオで実行する副作用付きアクション。
/// WorldState と ScenarioRuntimeState を入力として、決定論的に状態を更新する。
/// </summary>
public interface IScenarioAction
{
    /// <summary>
    /// アクションを実行する。
    /// </summary>
    /// <param name="world">シミュレーションの WorldState。null の場合は何もしない。</param>
    /// <param name="runtime">シナリオの進行状態。null の場合は WorldState のみを操作する。</param>
    void Execute(WorldState world, ScenarioRuntimeState runtime);
}

/// <summary>
/// WorldState.InjectEvent を用いて WorldEvent を発生させるアクション。
/// </summary>
[Serializable]
public class InjectWorldEventAction : IScenarioAction
{
    public WorldEventType Type;
    public int ActorId;
    public int TargetId;
    public int NodeId;
    public string Payload;

    /// <summary>直近の Execute で発行したイベント ID（まだ未実行なら null）。</summary>
    public long? LastInjectedEventId { get; private set; }

    public InjectWorldEventAction() { }

    public InjectWorldEventAction(WorldEventType type, int actorId, int targetId, int nodeId, string payload)
    {
        Type = type;
        ActorId = actorId;
        TargetId = targetId;
        NodeId = nodeId;
        Payload = payload;
    }

    public void Execute(WorldState world, ScenarioRuntimeState runtime)
    {
        if (world == null)
            return;

        var payload = Payload ?? string.Empty;
        LastInjectedEventId = world.InjectEvent(Type, ActorId, TargetId, NodeId, payload);
    }
}

/// <summary>
/// シナリオランタイムのフラグ集合にフラグを 1 つ追加するアクション。
/// </summary>
[Serializable]
public class SetFlagAction : IScenarioAction
{
    public string FlagName;

    public SetFlagAction() { }

    public SetFlagAction(string flagName)
    {
        FlagName = flagName ?? string.Empty;
    }

    public void Execute(WorldState world, ScenarioRuntimeState runtime)
    {
        if (runtime == null)
            return;

        if (string.IsNullOrEmpty(FlagName))
            return;

        if (runtime.Flags == null)
            runtime.Flags = new HashSet<string>();

        runtime.Flags.Add(FlagName);
    }
}

/// <summary>
/// 指定ノード上のエンティティに Intent を付与するアクション。
/// 既存 Intent と priority を比較し、高い priority の Intent のみを採用する。
/// </summary>
[Serializable]
public class GiveIntentToEntitiesAtNodeAction : IScenarioAction
{
    [Serializable]
    public struct IntentTemplate
    {
        /// <summary>生成する Intent の Goal 種別。</summary>
        public GoalType Goal;
        /// <summary>ターゲットノード ID。Goal によっては無視される場合がある。</summary>
        public int TargetNodeId;
        /// <summary>Intent.Priority。</summary>
        public int Priority;
        /// <summary>作成時刻からの有効期限までの tick 差分。</summary>
        public long ExpiresDeltaTick;
    }

    /// <summary>Intent を付与する対象ノード ID。</summary>
    public int NodeId;

    /// <summary>生成する Intent のテンプレート。</summary>
    public IntentTemplate Template;

    /// <summary>Intent 付与から除外する EntityId（未指定時は -1）。ExcludedEntityIds が null でない場合はそちらを優先。</summary>
    public int ExcludedEntityId = -1;

    /// <summary>Intent 付与から除外する EntityId のリスト（複数除外用）。null の場合は ExcludedEntityId のみ参照。</summary>
    public List<int> ExcludedEntityIds;

    public GiveIntentToEntitiesAtNodeAction() { }

    public GiveIntentToEntitiesAtNodeAction(int nodeId, IntentTemplate template, int excludedEntityId = -1)
    {
        NodeId = nodeId;
        Template = template;
        ExcludedEntityId = excludedEntityId;
    }

    public GiveIntentToEntitiesAtNodeAction(int nodeId, IntentTemplate template, List<int> excludedEntityIds)
    {
        NodeId = nodeId;
        Template = template;
        ExcludedEntityIds = excludedEntityIds;
    }

    public void Execute(WorldState world, ScenarioRuntimeState runtime)
    {
        if (world?.States == null)
            return;

        long tick = world.ClockTick;

        // 再現性のため EntityId 昇順で処理
        var orderedStates = world.States.OrderBy(kv => kv.Key.Value);
        foreach (var kv in orderedStates)
        {
            var eid = kv.Key;
            var state = kv.Value;

            if (state == null)
                continue;
            if (state.CurrentNode.Value != NodeId)
                continue;
            if (ExcludedEntityIds != null && ExcludedEntityIds.Count > 0)
            {
                if (ExcludedEntityIds.Contains(eid.Value))
                    continue;
            }
            else if (ExcludedEntityId >= 0 && eid.Value == ExcludedEntityId)
                continue;

            var newIntent = CreateIntentForEntity(eid, tick, Template);
            if (newIntent == null)
                continue;

            var current = state.Intent;
            // priority が既存より高いときだけ差し替える（既存 Intent が無ければ常にセット）
            if (current != null && current.Priority >= newIntent.Priority)
                continue;

            state.Intent = newIntent;
            state.RemainingNodePath = null;
            state.RemainingNodePathIndex = 0;
        }
    }

    static Intent CreateIntentForEntity(EntityId entityId, long tick, IntentTemplate template)
    {
        long expiresAt = tick + template.ExpiresDeltaTick;
        if (expiresAt <= tick)
            expiresAt = tick + 1;

        // 再現性のある ID 生成（scenario 未指定でも entityId / tick / goal で一意）
        string id = $"scenario-intent-{template.Goal}-{template.TargetNodeId}-e{entityId.Value}-t{tick}";

        switch (template.Goal)
        {
            case GoalType.Move:
                return IntentFactory.ScheduleMove(
                    id,
                    IntentSource.Script,
                    template.TargetNodeId,
                    tick,
                    expiresAt,
                    template.Priority);

            case GoalType.Investigate:
                return IntentFactory.Investigate(
                    id,
                    IntentSource.Script,
                    template.TargetNodeId,
                    -1,
                    -1,
                    tick,
                    expiresAt,
                    template.Priority);

            case GoalType.Flee:
                return IntentFactory.Flee(
                    id,
                    IntentSource.Script,
                    template.TargetNodeId,
                    -1,
                    tick,
                    expiresAt,
                    template.Priority);

            case GoalType.Wait:
                return IntentFactory.Wait(
                    id,
                    IntentSource.Script,
                    tick,
                    expiresAt,
                    template.Priority);

            default:
                return null;
        }
    }
}

