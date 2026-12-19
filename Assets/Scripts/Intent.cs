using System;
using UnityEngine;

/// <summary>
/// NPC が「次に何をするか」をシミュレーション側で表現するための Intent データモデル。
/// </summary>

/// <summary>Intent の発生元。</summary>
public enum IntentSource
{
    Simulator,
    Player,
    Script,
}

/// <summary>Intent の目的の種類。</summary>
public enum GoalType
{
    Move,
    Investigate,
    Flee,
    Wait,
}

/// <summary>実行するアクティビティの種類。</summary>
public enum ActivityType
{
    Idle,
    Travel,      // 移動中（intent セット時〜到着まで）
    Work,
    Investigating,
    Panic,       // パニック・逃走中（Flee 時は強制）
    Waiting,
}

/// <summary>Intent の状態。</summary>
public enum IntentStatus
{
    Pending,
    InProgress,
    Completed,
    Failed,
    Expired,
    Cancelled,
}

/// <summary>
/// NPC の「次に何をするか」を表す Intent。
/// 必須項目欠落時は Factory から生成されない。
/// </summary>
[Serializable]
public class Intent
{
    public string Id;
    public IntentSource Source;
    public GoalType Goal;
    /// <summary>目標ノード ID（未使用時は -1）。</summary>
    public int TargetNodeId;
    /// <summary>目標エンティティ ID（未使用時は -1）。</summary>
    public int TargetEntityId;
    /// <summary>目標イベント ID（未使用時は -1）。</summary>
    public int TargetEventId;
    public ActivityType TargetActivity;
    public int Priority;
    public long CreatedAtTick;
    public long ExpiresAtTick;
    public IntentStatus Status;

    /// <summary>
    /// JSON デシリアライズ用のパラメータなしコンストラクタ。
    /// 必須項目は Factory 経由でのみ担保する。
    /// </summary>
    public Intent() { }

    internal Intent(
        string id,
        IntentSource source,
        GoalType goal,
        int targetNodeId,
        int targetEntityId,
        int targetEventId,
        ActivityType targetActivity,
        int priority,
        long createdAtTick,
        long expiresAtTick,
        IntentStatus status)
    {
        Id = id;
        Source = source;
        Goal = goal;
        TargetNodeId = targetNodeId;
        TargetEntityId = targetEntityId;
        TargetEventId = targetEventId;
        TargetActivity = targetActivity;
        Priority = priority;
        CreatedAtTick = createdAtTick;
        ExpiresAtTick = expiresAtTick;
        Status = status;
    }

    /// <summary>
    /// JSON にシリアライズする。
    /// </summary>
    public string ToJson()
    {
        return JsonUtility.ToJson(this);
    }

    /// <summary>
    /// JSON から Intent をデシリアライズする。
    /// </summary>
    public static Intent FromJson(string json)
    {
        if (string.IsNullOrEmpty(json))
            return null;
        return JsonUtility.FromJson<Intent>(json);
    }
}

/// <summary>
/// Intent 生成用 Factory。必須項目が欠落している場合は null を返し、生成しない。
/// </summary>
public static class IntentFactory
{
    private const int NoTarget = -1;

    /// <summary>
    /// 指定ノードへの移動 Intent を生成する。
    /// targetNodeId が 0 未満の場合は null を返す。
    /// targetActivityAfterArrival: 到着後に切り替えるアクティビティ（省略時は Idle）。
    /// </summary>
    public static Intent ScheduleMove(
        string id,
        IntentSource source,
        int targetNodeId,
        long createdAtTick,
        long expiresAtTick,
        int priority = 0,
        ActivityType targetActivityAfterArrival = ActivityType.Idle)
    {
        if (string.IsNullOrEmpty(id) || targetNodeId < 0)
            return null;
        return new Intent(
            id,
            source,
            GoalType.Move,
            targetNodeId,
            NoTarget,
            NoTarget,
            targetActivityAfterArrival,
            priority,
            createdAtTick,
            expiresAtTick,
            IntentStatus.Pending);
    }

    /// <summary>
    /// 調査 Intent を生成する。targetNodeId / targetEntityId / targetEventId のいずれかが 0 以上である必要がある。
    /// </summary>
    public static Intent Investigate(
        string id,
        IntentSource source,
        int targetNodeId,
        int targetEntityId,
        int targetEventId,
        long createdAtTick,
        long expiresAtTick,
        int priority = 0)
    {
        if (string.IsNullOrEmpty(id))
            return null;
        if (targetNodeId < 0 && targetEntityId < 0 && targetEventId < 0)
            return null;
        return new Intent(
            id,
            source,
            GoalType.Investigate,
            targetNodeId < 0 ? NoTarget : targetNodeId,
            targetEntityId < 0 ? NoTarget : targetEntityId,
            targetEventId < 0 ? NoTarget : targetEventId,
            ActivityType.Investigating,
            priority,
            createdAtTick,
            expiresAtTick,
            IntentStatus.Pending);
    }

    /// <summary>
    /// 逃走 Intent を生成する。目標（逃げ先ノードまたは脅威エンティティ）が 0 以上である必要がある。
    /// </summary>
    public static Intent Flee(
        string id,
        IntentSource source,
        int targetNodeId,
        int targetEntityId,
        long createdAtTick,
        long expiresAtTick,
        int priority = 0)
    {
        if (string.IsNullOrEmpty(id))
            return null;
        if (targetNodeId < 0 && targetEntityId < 0)
            return null;
        return new Intent(
            id,
            source,
            GoalType.Flee,
            targetNodeId < 0 ? NoTarget : targetNodeId,
            targetEntityId < 0 ? NoTarget : targetEntityId,
            NoTarget,
            ActivityType.Panic,
            priority,
            createdAtTick,
            expiresAtTick,
            IntentStatus.Pending);
    }

    /// <summary>
    /// 待機 Intent を生成する。expiresAtTick は createdAtTick より後である必要がある（ここでは expiresAtTick のみ必須とする）。
    /// </summary>
    public static Intent Wait(
        string id,
        IntentSource source,
        long createdAtTick,
        long expiresAtTick,
        int priority = 0)
    {
        if (string.IsNullOrEmpty(id))
            return null;
        return new Intent(
            id,
            source,
            GoalType.Wait,
            NoTarget,
            NoTarget,
            NoTarget,
            ActivityType.Waiting,
            priority,
            createdAtTick,
            expiresAtTick,
            IntentStatus.Pending);
    }
}
