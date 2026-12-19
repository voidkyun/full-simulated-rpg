using System;
using System.Collections.Generic;

/// <summary>
/// 欲求などのスタブ。箱だけでもよい。
/// </summary>
[Serializable]
public class NeedsStub
{
    // 将来: 空腹・疲労・社交など
}

/// <summary>
/// 噂の話題を伝播時に変形する規則 1 件（「From」を「To のいずれか」に置換）。
/// </summary>
[Serializable]
public struct TopicMutationRule
{
    public string From;
    public string[] To;
}

/// <summary>
/// 噂・知識 1 件。伝播で confidence 低下・内容の簡易変形あり。変形規則は KnowledgeItem が持つ。
/// </summary>
[Serializable]
public struct KnowledgeItem
{
    /// <summary>話題の短い表現（伝播で変形されうる）。</summary>
    public string Topic;

    /// <summary>元になった WorldEvent の Id。</summary>
    public long EventId;

    /// <summary>確信度 0～1。直接目撃=1、伝播で低下。</summary>
    public float Confidence;

    /// <summary>この知識を取得した tick。</summary>
    public long AcquiredTick;

    /// <summary>伝播元の EntityId（直接目撃は -1）。</summary>
    public int Source;

    /// <summary>伝播時の話題変形規則（null のときは変形しない）。</summary>
    public TopicMutationRule[] MutationRules;

    public KnowledgeItem(string topic, long eventId, float confidence, long acquiredTick, int source,
        TopicMutationRule[] mutationRules = null)
    {
        Topic = topic ?? "";
        EventId = eventId;
        Confidence = Math.Max(0f, Math.Min(1f, confidence));
        AcquiredTick = acquiredTick;
        Source = source;
        MutationRules = mutationRules;
    }
}

/// <summary>
/// 知識・噂の保持。KnowledgeItem のリストを持つ。
/// </summary>
[Serializable]
public class KnowledgeStub
{
    /// <summary>持っている噂・知識のリスト。</summary>
    public List<KnowledgeItem> Items;

    public KnowledgeStub()
    {
        Items = new List<KnowledgeItem>();
    }

    /// <summary>指定イベントについての知識を既に持っているか。</summary>
    public bool HasEvent(long eventId)
    {
        if (Items == null) return false;
        foreach (var k in Items)
            if (k.EventId == eventId) return true;
        return false;
    }
}

/// <summary>
/// 他エンティティとの関係のスタブ。箱だけでもよい。
/// </summary>
[Serializable]
public class RelationsStub
{
    // 将来: 友好度・嫌悪など
}

/// <summary>
/// エンティティの現在状態（位置・移動・アクティビティ・Intent・needs 等）。
/// シーンに依存しない世界状態の一部。
/// </summary>
[Serializable]
public class EntityState
{
    /// <summary>現在いるノード ID。</summary>
    public NodeId CurrentNode;

    /// <summary>移動中の場合の状態（null は移動していない）。</summary>
    public MoveState MoveState;

    /// <summary>「いま何してるか」（type, startedAtTick, reason, relatedNode/entity, untilTick）。null のときは Idle 扱い。</summary>
    public ActivityStateData Activity;

    /// <summary>現在のアクティビティ種類のショートカット（Activity?.Type ?? Idle）。</summary>
    public ActivityType ActivityState => Activity?.Type ?? ActivityType.Idle;

    /// <summary>現在の Intent（なしは null）。</summary>
    public Intent Intent;

    /// <summary>移動 Intent 用の残り経路（ノード ID の並び）。先頭が次の移動先。RequestMove で設定され、到着ごとに先頭を消費する。</summary>
    public int[] RemainingNodePath;

    /// <summary>RemainingNodePath の有効開始インデックス。先頭消費は Index のインクリメントで表現する。</summary>
    public int RemainingNodePathIndex;

    /// <summary>欲求などのスタブ。</summary>
    public NeedsStub Needs;

    /// <summary>知識のスタブ。</summary>
    public KnowledgeStub Knowledge;

    /// <summary>他エンティティとの関係のスタブ。</summary>
    public RelationsStub Relations;

    /// <summary>現在適用中のスケジュール名（WorldState.Schedules のキー）。未設定時は EntityDefinition.ScheduleRef にフォールバック。可変。</summary>
    public string ScheduleRef;

    public EntityState() { }

    public EntityState(
        NodeId currentNode,
        MoveState moveState = null,
        ActivityStateData activity = null,
        Intent intent = null,
        NeedsStub needs = null,
        KnowledgeStub knowledge = null,
        RelationsStub relations = null)
    {
        CurrentNode = currentNode;
        MoveState = moveState;
        Activity = activity ?? new ActivityStateData(ActivityType.Idle, 0);
        Intent = intent;
        Needs = needs ?? new NeedsStub();
        Knowledge = knowledge ?? new KnowledgeStub();
        Relations = relations ?? new RelationsStub();
    }
}
