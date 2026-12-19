using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// 世界状態。シムを Scene に依存させないための骨格。
/// 新規生成 → tick 進行 → 保存 → 復元ができる。
/// </summary>
public class WorldState
{
    WorldClock _worldClock;

    /// <summary>シーンに存在する場合はここを設定し、ClockTick は WorldClock を参照する。null のときは _clockTick を使用（保存・復元・ヘッドレス用）。設定時に OnTick へ Tick を登録する。</summary>
    public WorldClock WorldClock
    {
        get => _worldClock;
        set
        {
            if (_worldClock != null)
                _worldClock.OnTick -= Tick;
            _worldClock = value;
            if (_worldClock != null)
                _worldClock.OnTick += Tick;
        }
    }

    long _clockTick;

    /// <summary>現在の tick 数。WorldClock が設定されていればその TotalTicks、そうでなければ内部 _clockTick。</summary>
    public long ClockTick
    {
        get => WorldClock != null ? WorldClock.TotalTicks : _clockTick;
        set => _clockTick = value;
    }

    /// <summary>再現用 RNG 状態。</summary>
    public RngState RngState { get; set; }

    /// <summary>エンティティ定義（EntityId → EntityDefinition）。</summary>
    public Dictionary<EntityId, EntityDefinition> Defs { get; private set; }

    /// <summary>エンティティ状態（EntityId → EntityState）。</summary>
    public Dictionary<EntityId, EntityState> States { get; private set; }

    /// <summary>イベントログ（WorldEvent の並び）。観測・デバッグ・噂・記憶の基盤。</summary>
    public List<WorldEvent> EventLog { get; private set; }

    /// <summary>スケジュール定義（名前 → ScheduleDefinition）。EntityDefinition.ScheduleRef で参照。保存・復元には含めない。</summary>
    public Dictionary<string, ScheduleDefinition> Schedules { get; private set; }

    /// <summary>シナリオ進行状態（scenarioKey → ScenarioRuntimeState）。セーブ/ロード対象。</summary>
    public Dictionary<string, ScenarioRuntimeState> Scenarios { get; private set; }

    /// <summary>噂伝播の対象ノード ID。null/空のときは伝播しない。demo が WorldState 生成時に設定する。</summary>
    public int[] PropagationNodeIds { get; set; }

    long _nextEventId;

    /// <summary>Tick の先頭で呼ばれるコールバック（シーン依存の割り込みなどは GameRunner から登録）。</summary>
    public Action<WorldState, long> OnTickCallback;

    public WorldState()
    {
        Defs = new Dictionary<EntityId, EntityDefinition>();
        States = new Dictionary<EntityId, EntityState>();
        EventLog = new List<WorldEvent>();
        Schedules = new Dictionary<string, ScheduleDefinition>();
        Scenarios = new Dictionary<string, ScenarioRuntimeState>();
    }

    /// <summary>WorldEvent を生成して EventLog に追加し、EventBus で発行する。</summary>
    void AppendEvent(WorldEventType type, int actorId, int targetId, int nodeIdValue, string payload)
    {
        var ev = new WorldEvent
        {
            Id = _nextEventId++,
            Tick = ClockTick,
            Type = type,
            ActorId = actorId,
            TargetId = targetId,
            NodeIdValue = nodeIdValue,
            Payload = payload
        };
        EventLog.Add(ev);
        EventBus.Publish(ev);
    }

    /// <summary>外部からイベントを追加する（GameRunner のデモ事件など）。EventLog に追加し EventBus で発行。戻り値は発行したイベントの Id。</summary>
    public long InjectEvent(WorldEventType type, int actorId, int targetId, int nodeIdValue, string payload)
    {
        var ev = new WorldEvent
        {
            Id = _nextEventId++,
            Tick = ClockTick,
            Type = type,
            ActorId = actorId,
            TargetId = targetId,
            NodeIdValue = nodeIdValue,
            Payload = payload
        };
        EventLog.Add(ev);
        EventBus.Publish(ev);
        return ev.Id;
    }

    /// <summary>
    /// スケジュールエントリの行先（Home/Work/Leisure/None）を EntityDefinition からノード ID に解決する。
    /// </summary>
    static int ResolveDestinationNode(EntityDefinition def, ScheduleEntry entry)
    {
        if (def == null || entry == null)
            return -1;
        switch (entry.Destination)
        {
            case ScheduleDestination.Home: return def.HomeNode.Value;
            case ScheduleDestination.Work: return def.WorkNode.Value;
            case ScheduleDestination.Leisure: return def.LeisureNode.Value;
            case ScheduleDestination.None:
            default:
                return entry.NodeId >= 0 ? entry.NodeId : -1;
        }
    }

    /// <summary>
    /// 1 tick 進行させる。WorldClock が無いときのみ _clockTick を進める（WorldClock があるときはそちらが単一ソース）。Rng は常に進める。
    /// 移動中エンティティの MoveState.RemainingTicks を 1 減らし、0 になったら到達（CurrentNode 更新・MoveState=null・Arrived 発行）。
    /// </summary>
    public void Tick()
    {
        if (WorldClock == null)
            _clockTick++;
        RngState = new RngState(RngState.Seed, RngState.CallCount + 1);

        var tick = ClockTick;

        OnTickCallback?.Invoke(this, tick);

        // 再現性のため EntityId 昇順で処理（セーブ/ロードと一致させる）
        var statesOrdered = States.OrderBy(kv => kv.Key.Value).ToList();

        // 期限切れ Intent を Expired に
        foreach (var kv in statesOrdered)
        {
            var state = kv.Value;
            if (state.Intent == null || state.Intent.ExpiresAtTick < 0)
                continue;
            if (tick >= state.Intent.ExpiresAtTick && (state.Intent.Status == IntentStatus.Pending || state.Intent.Status == IntentStatus.InProgress))
            {
                state.Intent.Status = IntentStatus.Expired;
                AppendEvent(WorldEventType.IntentChanged, kv.Key.Value, -1, state.Intent.TargetNodeId, "Expired");
            }
        }

        // スケジュール → Intent: 時刻境界で該当 ScheduleEntry を選び、優先度で差し替え
        var dayStartTick = Constances.DayStartTick(tick);
        var tickOfDay = tick - dayStartTick;
        if (tickOfDay < 0)
            tickOfDay += Constances.TicksPerGameDay;
        foreach (var kv in statesOrdered)
        {
            var eid = kv.Key;
            var state = kv.Value;
            if (!Defs.TryGetValue(eid, out var def))
                continue;
            var scheduleKey = !string.IsNullOrEmpty(state.ScheduleRef) ? state.ScheduleRef : def?.ScheduleRef;
            if (string.IsNullOrEmpty(scheduleKey))
                continue;
            if (!Schedules.TryGetValue(scheduleKey, out var schedule))
                continue;
            var entry = schedule.GetEntryForTick(tickOfDay);
            if (entry == null)
                continue;
            var targetNodeId = ResolveDestinationNode(def, entry);
            if (targetNodeId < 0)
                continue;
            var expiresAtTick = entry.StartTick > entry.EndTick
                ? dayStartTick + Constances.TicksPerGameDay + entry.EndTick
                : dayStartTick + entry.EndTick;
            var shouldReplace = state.Intent == null
                || (state.Intent.Status != IntentStatus.Pending && state.Intent.Status != IntentStatus.InProgress)
                || entry.Priority > state.Intent.Priority
                || (entry.CanBeInterrupted && entry.Priority >= state.Intent.Priority);
            if (!shouldReplace)
                continue;
            var intentId = $"schedule-{eid.Value}-{entry.StartTick}-{tickOfDay}";
            var newIntent = IntentFactory.ScheduleMove(
                intentId,
                IntentSource.Script,
                targetNodeId,
                tick,
                expiresAtTick,
                entry.Priority,
                entry.ActivityType);
            if (newIntent == null)
                continue;
            state.Intent = newIntent;
            state.RemainingNodePath = null;
            state.RemainingNodePathIndex = 0;
            AppendEvent(WorldEventType.IntentChanged, eid.Value, -1, targetNodeId, $"ScheduleMove(target={targetNodeId},activity={entry.ActivityType})");
        }

        // Panic/Flee: Flee Intent が有効なときは activity = Panic を強制
        foreach (var kv in statesOrdered)
        {
            var state = kv.Value;
            if (state.Intent == null || state.Intent.Goal != GoalType.Flee)
                continue;
            if (state.Intent.Status != IntentStatus.Pending && state.Intent.Status != IntentStatus.InProgress)
                continue;
            state.Activity = new ActivityStateData(
                ActivityType.Panic,
                tick,
                state.Intent.TargetNodeId >= 0 ? state.Intent.TargetNodeId : -1,
                state.Intent.TargetEntityId >= 0 ? state.Intent.TargetEntityId : -1,
                state.Intent.ExpiresAtTick);
            AppendEvent(WorldEventType.ActivityChanged, kv.Key.Value, -1, state.Intent.TargetNodeId >= 0 ? state.Intent.TargetNodeId : -1, state.Activity.ToLogString());
        }

        // 離散移動: remainingTicks が 0 でない MoveState をすべて 1 tick 進め、0 で到達処理
        foreach (var kv in statesOrdered)
        {
            var eid = kv.Key;
            var state = kv.Value;
            if (state.MoveState == null)
                continue;
            state.MoveState.RemainingTicks--;
            if (state.MoveState.RemainingTicks > 0)
                continue;
            var arrivedNode = state.MoveState.ToNode;
            state.CurrentNode = arrivedNode;
            state.MoveState = null;
            AppendEvent(WorldEventType.Arrived, eid.Value, -1, arrivedNode.Value, null);

            // 移動 Intent の経路を 1 ノード消費。残りがなければ完了し、activity を intent.targetActivity に切替
            if (state.Intent != null
                && (state.Intent.Goal == GoalType.Move || state.Intent.Goal == GoalType.Investigate || state.Intent.Goal == GoalType.Flee)
                && state.RemainingNodePath != null && state.RemainingNodePathIndex < state.RemainingNodePath.Length
                && state.RemainingNodePath[state.RemainingNodePathIndex] == arrivedNode.Value)
            {
                state.RemainingNodePathIndex++;
                if (state.RemainingNodePathIndex >= state.RemainingNodePath.Length)
                {
                    state.Intent.Status = IntentStatus.Completed;
                    var arrivedTick = ClockTick;
                    state.Activity = state.Activity ?? new ActivityStateData(ActivityType.Idle, arrivedTick);
                    state.Activity = new ActivityStateData(
                        state.Intent.TargetActivity,
                        arrivedTick,
                        arrivedNode.Value,
                        -1,
                        -1);
                    AppendEvent(WorldEventType.ActivityChanged, eid.Value, -1, arrivedNode.Value, state.Activity.ToLogString());
                }
            }
        }

        // RequestMove: Move / Investigate / Flee Intent で MoveState が null のとき、経路の次辺を MoveState にセット（パスなしなら Intent を Failed）
        foreach (var kv in statesOrdered)
        {
            var state = kv.Value;
            if (state.Intent == null)
                continue;
            if (state.Intent.Goal != GoalType.Move && state.Intent.Goal != GoalType.Investigate && state.Intent.Goal != GoalType.Flee)
                continue;
            if (state.Intent.TargetNodeId < 0)
                continue;
            if (state.Intent.Status != IntentStatus.Pending && state.Intent.Status != IntentStatus.InProgress)
                continue;
            if (state.MoveState != null)
                continue;

            var hasPath = state.RemainingNodePath != null && state.RemainingNodePathIndex < state.RemainingNodePath.Length;
            if (!hasPath)
            {
                var path = Map.GetPath(state.CurrentNode.Value, state.Intent.TargetNodeId);
                if (path == null || path.Count == 0)
                {
                    state.Intent.Status = IntentStatus.Failed;
                    AppendEvent(WorldEventType.IntentChanged, kv.Key.Value, -1, state.Intent.TargetNodeId, "Failed(no path)");
                    Debug.Log($"RequestMove: no path to target node {state.Intent.TargetNodeId} from {state.CurrentNode.Value}");
                    continue;
                }
                if (path.Count == 1)
                {
                    state.Intent.Status = IntentStatus.Completed;
                    state.Activity = new ActivityStateData(
                        state.Intent.TargetActivity,
                        ClockTick,
                        state.CurrentNode.Value,
                        -1,
                        -1);
                    AppendEvent(WorldEventType.IntentChanged, kv.Key.Value, -1, state.CurrentNode.Value, "Completed(already at target)");
                    AppendEvent(WorldEventType.ActivityChanged, kv.Key.Value, -1, state.CurrentNode.Value, state.Activity.ToLogString());
                    continue;
                }
                state.RemainingNodePath = new int[path.Count - 1];
                for (int i = 1; i < path.Count; i++)
                    state.RemainingNodePath[i - 1] = path[i];
                state.RemainingNodePathIndex = 0;
            }

            int nextNode = state.RemainingNodePath[state.RemainingNodePathIndex];
            int weight = Map.GetEdgeWeightTicks(state.CurrentNode.Value, nextNode);
            if (weight <= 0)
            {
                state.Intent.Status = IntentStatus.Failed;
                AppendEvent(WorldEventType.IntentChanged, kv.Key.Value, -1, nextNode, "Failed(invalid edge)");
                Debug.Log($"RequestMove: invalid edge from {state.CurrentNode.Value} to {nextNode}");
                continue;
            }
            state.MoveState = new MoveState(state.CurrentNode, new NodeId(nextNode), weight, weight);
            // intent をセットしたら activity = Travel（移動開始）
            state.Activity = new ActivityStateData(ActivityType.Travel, tick, nextNode, -1, -1);
            AppendEvent(WorldEventType.ActivityChanged, kv.Key.Value, -1, nextNode, state.Activity.ToLogString());
            AppendEvent(WorldEventType.IntentChanged, kv.Key.Value, -1, state.Intent.TargetNodeId, "InProgress");
            state.Intent.Status = IntentStatus.InProgress;
        }

        RunKnowledgePropagation();
    }

    /// <summary>
    /// 酒場・市場など特定ノードにいるエンティティ同士で噂を伝播する。伝播で confidence 低下・話題の簡易変形。
    /// </summary>
    void RunKnowledgePropagation()
    {
        var rng = RngState;
        var nodeToEntities = new Dictionary<int, List<EntityId>>();
        foreach (var kv in States.OrderBy(kv => kv.Key.Value))
        {
            int n = kv.Value.CurrentNode.Value;
            if (n < 0) continue;
            if (!nodeToEntities.ContainsKey(n))
                nodeToEntities[n] = new List<EntityId>();
            nodeToEntities[n].Add(kv.Key);
        }

        int[] propagationNodes = PropagationNodeIds ?? System.Array.Empty<int>();
        const int spreadProbabilityPercent = 28;
        const float confidenceDecay = 0.8f;

        foreach (int nodeId in propagationNodes)
        {
            if (!nodeToEntities.TryGetValue(nodeId, out var entities) || entities.Count < 2)
                continue;

            foreach (var tellerId in entities)
            {
                var tellerState = States[tellerId];
                if (tellerState.Knowledge?.Items == null || tellerState.Knowledge.Items.Count == 0)
                    continue;

                int roll = RngState.NextInt(rng, 100, out rng);
                if (roll >= spreadProbabilityPercent)
                    continue;

                int itemIndex = RngState.NextInt(rng, tellerState.Knowledge.Items.Count, out rng);
                var item = tellerState.Knowledge.Items[itemIndex];

                int hearerIndex = RngState.NextInt(rng, entities.Count, out rng);
                var hearerId = entities[hearerIndex];
                if (hearerId.Equals(tellerId))
                    continue;

                var hearerState = States[hearerId];
                if (hearerState.Knowledge == null)
                    hearerState.Knowledge = new KnowledgeStub();
                if (hearerState.Knowledge.HasEvent(item.EventId))
                    continue;
                if (hearerState.Knowledge.Items == null)
                    hearerState.Knowledge.Items = new List<KnowledgeItem>();

                string mutatedTopic = ApplyMutationRules(item.Topic, item.MutationRules, ref rng);
                float newConf = item.Confidence * confidenceDecay;
                hearerState.Knowledge.Items.Add(new KnowledgeItem(
                    mutatedTopic, item.EventId, newConf, ClockTick, tellerId.Value, item.MutationRules));
            }
        }

        RngState = rng;
    }

    /// <summary>
    /// KnowledgeItem の変形規則に従って話題を 1 件変形する。規則が null/空のときはそのまま返す。
    /// </summary>
    static string ApplyMutationRules(string topic, TopicMutationRule[] rules, ref RngState rng)
    {
        if (string.IsNullOrEmpty(topic) || rules == null || rules.Length == 0)
            return topic;
        int ruleIndex = RngState.NextInt(rng, rules.Length, out rng);
        var rule = rules[ruleIndex];
        if (string.IsNullOrEmpty(rule.From) || rule.To == null || rule.To.Length == 0)
            return topic;
        if (!topic.Contains(rule.From))
            return topic;
        int toIndex = RngState.NextInt(rng, rule.To.Length, out rng);
        return topic.Replace(rule.From, rule.To[toIndex]);
    }

    /// <summary>
    /// 現在の世界状態を JSON にシリアライズする。
    /// </summary>
    public string SaveToJson()
    {
        var stateOrdered = States.OrderBy(kv => kv.Key.Value).ToList();
        var snapshot = new WorldStateSnapshot
        {
            ClockTick = ClockTick,
            RngState = RngState,
            NextEventId = _nextEventId,
            EntityIds = new int[Defs.Count],
            Definitions = new EntityDefinition[Defs.Count],
            DefHomeNodeValues = new int[Defs.Count],
            DefWorkNodeValues = new int[Defs.Count],
            DefLeisureNodeValues = new int[Defs.Count],
            StateEntityIds = new int[States.Count],
            EntityStates = new EntityState[States.Count],
            StateCurrentNodeValues = new int[States.Count],
            StateMoveFromNodeValues = new int[States.Count],
            StateMoveToNodeValues = new int[States.Count],
            StateRemainingNodePathLengths = new int[States.Count],
            StateRemainingNodePathFlat = null,
            IntentJsonByStateIndex = new string[States.Count],
            EventLogEntries = EventLog.ToArray(),
            ScenarioKeys = Scenarios != null ? Scenarios.Keys.ToArray() : null,
            ScenarioSnapshotJsonByKeyIndex = Scenarios != null && Scenarios.Count > 0
                ? Scenarios.OrderBy(kv => kv.Key).Select(kv => JsonUtility.ToJson(ScenarioRuntimeState.Snapshot.From(kv.Value))).ToArray()
                : null
        };
        var pathFlat = new List<int>();
        var defOrdered = Defs.OrderBy(kv => kv.Key.Value).ToList();
        for (int i = 0; i < defOrdered.Count; i++)
        {
            var def = defOrdered[i].Value;
            snapshot.EntityIds[i] = defOrdered[i].Key.Value;
            snapshot.Definitions[i] = def;
            snapshot.DefHomeNodeValues[i] = def.HomeNode.Value;
            snapshot.DefWorkNodeValues[i] = def.WorkNode.Value;
            snapshot.DefLeisureNodeValues[i] = def.LeisureNode.Value;
        }
        for (int i = 0; i < stateOrdered.Count; i++)
        {
            var state = stateOrdered[i].Value;
            snapshot.StateEntityIds[i] = stateOrdered[i].Key.Value;
            snapshot.EntityStates[i] = state;
            snapshot.StateCurrentNodeValues[i] = state.CurrentNode.Value;
            if (state.MoveState != null)
            {
                snapshot.StateMoveFromNodeValues[i] = state.MoveState.FromNode.Value;
                snapshot.StateMoveToNodeValues[i] = state.MoveState.ToNode.Value;
            }
            else
            {
                snapshot.StateMoveFromNodeValues[i] = -1;
                snapshot.StateMoveToNodeValues[i] = -1;
            }
            if (state.RemainingNodePath != null && state.RemainingNodePathIndex < state.RemainingNodePath.Length)
            {
                int len = state.RemainingNodePath.Length - state.RemainingNodePathIndex;
                snapshot.StateRemainingNodePathLengths[i] = len;
                for (int j = state.RemainingNodePathIndex; j < state.RemainingNodePath.Length; j++)
                    pathFlat.Add(state.RemainingNodePath[j]);
            }
            else
                snapshot.StateRemainingNodePathLengths[i] = 0;
            snapshot.IntentJsonByStateIndex[i] = state.Intent != null
                ? state.Intent.ToJson()
                : null;
        }
        snapshot.StateRemainingNodePathFlat = pathFlat.Count > 0 ? pathFlat.ToArray() : null;
        return JsonUtility.ToJson(snapshot);
    }

    /// <summary>
    /// JSON から世界状態を復元する。
    /// </summary>
    public static WorldState RestoreFromJson(string json)
    {
        if (string.IsNullOrEmpty(json))
            return null;
        var snapshot = JsonUtility.FromJson<WorldStateSnapshot>(json);
        if (snapshot == null)
            return null;
        var world = new WorldState
        {
            ClockTick = snapshot.ClockTick,
            RngState = snapshot.RngState
        };
        world._nextEventId = snapshot.NextEventId;
        if (snapshot.EntityIds != null && snapshot.Definitions != null)
        {
            int n = Math.Min(snapshot.EntityIds.Length, snapshot.Definitions.Length);
            for (int i = 0; i < n; i++)
            {
                var def = snapshot.Definitions[i];
                world.Defs[new EntityId(snapshot.EntityIds[i])] = def;
                if (snapshot.DefHomeNodeValues != null && i < snapshot.DefHomeNodeValues.Length)
                {
                    def.HomeNode = new NodeId(snapshot.DefHomeNodeValues[i]);
                    if (snapshot.DefWorkNodeValues != null && i < snapshot.DefWorkNodeValues.Length)
                        def.WorkNode = new NodeId(snapshot.DefWorkNodeValues[i]);
                    if (snapshot.DefLeisureNodeValues != null && i < snapshot.DefLeisureNodeValues.Length)
                        def.LeisureNode = new NodeId(snapshot.DefLeisureNodeValues[i]);
                }
            }
        }
        if (snapshot.StateEntityIds != null && snapshot.EntityStates != null)
        {
            int n = Math.Min(snapshot.StateEntityIds.Length, snapshot.EntityStates.Length);
            for (int i = 0; i < n; i++)
            {
                var eid = new EntityId(snapshot.StateEntityIds[i]);
                var state = snapshot.EntityStates[i];
                world.States[eid] = state;
                if (snapshot.StateCurrentNodeValues != null && i < snapshot.StateCurrentNodeValues.Length)
                    state.CurrentNode = new NodeId(snapshot.StateCurrentNodeValues[i]);
                if (snapshot.StateMoveFromNodeValues != null && i < snapshot.StateMoveFromNodeValues.Length)
                {
                    if (snapshot.StateMoveFromNodeValues[i] >= 0 && state.MoveState != null && snapshot.StateMoveToNodeValues != null
                        && i < snapshot.StateMoveToNodeValues.Length)
                    {
                        state.MoveState.FromNode = new NodeId(snapshot.StateMoveFromNodeValues[i]);
                        state.MoveState.ToNode = new NodeId(snapshot.StateMoveToNodeValues[i]);
                    }
                    else if (snapshot.StateMoveFromNodeValues[i] < 0)
                        state.MoveState = null;
                }
                if (snapshot.StateRemainingNodePathLengths != null && snapshot.StateRemainingNodePathFlat != null
                    && i < snapshot.StateRemainingNodePathLengths.Length && snapshot.StateRemainingNodePathLengths[i] > 0)
                {
                    int len = snapshot.StateRemainingNodePathLengths[i];
                    int offset = 0;
                    for (int j = 0; j < i && j < snapshot.StateRemainingNodePathLengths.Length; j++)
                        offset += snapshot.StateRemainingNodePathLengths[j];
                    state.RemainingNodePath = new int[len];
                    for (int k = 0; k < len && offset + k < snapshot.StateRemainingNodePathFlat.Length; k++)
                        state.RemainingNodePath[k] = snapshot.StateRemainingNodePathFlat[offset + k];
                    state.RemainingNodePathIndex = 0;
                }
                if (snapshot.IntentJsonByStateIndex != null && i < snapshot.IntentJsonByStateIndex.Length
                    && !string.IsNullOrEmpty(snapshot.IntentJsonByStateIndex[i]))
                    state.Intent = Intent.FromJson(snapshot.IntentJsonByStateIndex[i]);
            }
        }
        if (snapshot.EventLogEntries != null)
            world.EventLog.AddRange(snapshot.EventLogEntries);
        if (snapshot.ScenarioKeys != null && snapshot.ScenarioSnapshotJsonByKeyIndex != null)
        {
            int n = Math.Min(snapshot.ScenarioKeys.Length, snapshot.ScenarioSnapshotJsonByKeyIndex.Length);
            for (int i = 0; i < n; i++)
            {
                var key = snapshot.ScenarioKeys[i];
                var scenarioJson = snapshot.ScenarioSnapshotJsonByKeyIndex[i];
                if (string.IsNullOrEmpty(key) || string.IsNullOrEmpty(scenarioJson)) continue;
                var snap = JsonUtility.FromJson<ScenarioRuntimeState.Snapshot>(scenarioJson);
                if (snap != null)
                    world.Scenarios[key] = snap.ToRuntimeState();
            }
        }
        return world;
    }

    [Serializable]
    private class WorldStateSnapshot
    {
        public long ClockTick;
        public RngState RngState;
        public long NextEventId;
        public int[] EntityIds;
        public EntityDefinition[] Definitions;
        /// <summary>NodeId が readonly で JsonUtility 復元されないため明示保存。</summary>
        public int[] DefHomeNodeValues;
        public int[] DefWorkNodeValues;
        public int[] DefLeisureNodeValues;
        public int[] StateEntityIds;
        public EntityState[] EntityStates;
        /// <summary>EntityState.CurrentNode を確実に復元するため明示保存。</summary>
        public int[] StateCurrentNodeValues;
        /// <summary>MoveState の FromNode/ToNode を確実に復元するため明示保存。null 時は -1。</summary>
        public int[] StateMoveFromNodeValues;
        public int[] StateMoveToNodeValues;
        /// <summary>RemainingNodePath の残り長さ（EntityId 順）。</summary>
        public int[] StateRemainingNodePathLengths;
        /// <summary>RemainingNodePath の残り部分を連結した配列。</summary>
        public int[] StateRemainingNodePathFlat;
        /// <summary>EntityState の Intent を確実に復元するため別途 JSON で保持。Unity JsonUtility のネスト復元に依存しない。</summary>
        public string[] IntentJsonByStateIndex;
        public WorldEvent[] EventLogEntries;
        /// <summary>シナリオ進行状態のキー（scenarioKey の並び）。</summary>
        public string[] ScenarioKeys;
        /// <summary>シナリオ進行状態のスナップショット JSON（ScenarioKeys と同順）。Unity JsonUtility のネスト復元に依存しない。</summary>
        public string[] ScenarioSnapshotJsonByKeyIndex;
    }
}
