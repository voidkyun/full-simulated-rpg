using System;
using System.Collections.Generic;

/// <summary>
/// スケジュール行先。None のときは NodeId を直接使用する。
/// </summary>
public enum ScheduleDestination
{
    None,
    Home,
    Work,
    Leisure,
}

/// <summary>
/// 1 日スケジュールの 1 エントリ。開始・終了時刻（tick、1 tick = 1 ゲーム秒）と行先・アクティビティ・優先度を持つ。
/// </summary>
[Serializable]
public class ScheduleEntry
{
    /// <summary>開始時刻（その日の先頭からの tick、0 ～ TicksPerGameDay-1）。</summary>
    public long StartTick;

    /// <summary>終了時刻（その日の tick）。この時刻に expires する Intent を発行する。24:00:00 のときは TicksPerGameDay。</summary>
    public long EndTick;

    /// <summary>行先（Home / Work / Leisure）。None のときは NodeId を使用。</summary>
    public ScheduleDestination Destination;

    /// <summary>行先ノード ID（Destination が None のときのみ有効。未使用時は -1）。</summary>
    public int NodeId;

    /// <summary>この時間帯のアクティビティ種類（到着後に設定する ActivityType）。</summary>
    public ActivityType ActivityType;

    /// <summary>Intent の優先度。既存 Intent との比較で差し替えに使用。</summary>
    public int Priority;

    /// <summary>より高い優先度の Intent で割り込み可能か。</summary>
    public bool CanBeInterrupted;

    public ScheduleEntry() { }

    public ScheduleEntry(
        long startTick,
        long endTick,
        ScheduleDestination destination,
        int nodeId,
        ActivityType activityType,
        int priority,
        bool canBeInterrupted = true)
    {
        StartTick = startTick;
        EndTick = endTick;
        Destination = destination;
        NodeId = nodeId;
        ActivityType = activityType;
        Priority = priority;
        CanBeInterrupted = canBeInterrupted;
    }
}

/// <summary>
/// スケジュール定義。名前とエントリリスト。EntityDefinition.ScheduleRef で参照する。
/// </summary>
[Serializable]
public class ScheduleDefinition
{
    /// <summary>スケジュール名（ScheduleRef と一致させる）。</summary>
    public string Name;

    /// <summary>時間順に並んだエントリ（StartTick でソート済みを想定）。</summary>
    public List<ScheduleEntry> Entries;

    public ScheduleDefinition()
    {
        Entries = new List<ScheduleEntry>();
    }

    public ScheduleDefinition(string name, List<ScheduleEntry> entries)
    {
        Name = name ?? "";
        Entries = entries ?? new List<ScheduleEntry>();
    }

    /// <summary>
    /// 指定したその日の tick（0 ～ TicksPerGameDay-1）が含まれるエントリを返す。なければ null。
    /// </summary>
    public ScheduleEntry GetEntryForTick(long tickOfDay)
    {
        if (Entries == null || Entries.Count == 0)
            return null;
        var t = tickOfDay % Constances.TicksPerGameDay;
        if (t < 0)
            t += Constances.TicksPerGameDay;
        foreach (var e in Entries)
        {
            if (e.StartTick <= t && t < e.EndTick)
                return e;
            // 日をまたぐ場合: StartTick > EndTick なら [StartTick, TicksPerGameDay) または [0, EndTick)
            if (e.StartTick > e.EndTick)
            {
                if (t >= e.StartTick || t < e.EndTick)
                    return e;
            }
        }
        return null;
    }
}
