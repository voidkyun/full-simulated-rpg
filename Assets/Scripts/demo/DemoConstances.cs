using System.Collections.Generic;

namespace Demo
{
/// <summary>
/// デモ用の島マップ・スケジュール定義。Scripts/ の「デフォルト」実装を demo/ に分離（Issue #41）。
/// </summary>
public static class DemoConstances
{
    /// <summary>環礁の孤島（中央ラグーンあり）のウェイポイントノード ID。</summary>
    public static class IslandNodeId
    {
        public const int Port = 0;
        public const int Market = 1;
        public const int Tavern = 2;
        public const int Office = 3;
        public const int House1 = 4;
        public const int House2 = 5;
        public const int House3 = 6;
        public const int LagoonRestricted = 7;
    }

    /// <summary>島マップのグラフデータ（ノード・辺）。</summary>
    public static class IslandGraph
    {
        public static IReadOnlyList<Map.NodeDef> Nodes { get; } = new List<Map.NodeDef>
        {
            new Map.NodeDef(IslandNodeId.Port, "港"),
            new Map.NodeDef(IslandNodeId.Market, "市場"),
            new Map.NodeDef(IslandNodeId.Tavern, "酒場"),
            new Map.NodeDef(IslandNodeId.Office, "役所"),
            new Map.NodeDef(IslandNodeId.House1, "住居1"),
            new Map.NodeDef(IslandNodeId.House2, "住居2"),
            new Map.NodeDef(IslandNodeId.House3, "住居3"),
            new Map.NodeDef(IslandNodeId.LagoonRestricted, "ラグーン立入禁止区域"),
        };

        public static IReadOnlyList<Map.EdgeDef> Edges { get; } = new List<Map.EdgeDef>
        {
            new Map.EdgeDef(IslandNodeId.Port, IslandNodeId.Market, 600),
            new Map.EdgeDef(IslandNodeId.Port, IslandNodeId.Office, 360),
            new Map.EdgeDef(IslandNodeId.Port, IslandNodeId.LagoonRestricted, 500),
            new Map.EdgeDef(IslandNodeId.Market, IslandNodeId.Tavern, 180),
            new Map.EdgeDef(IslandNodeId.Market, IslandNodeId.Office, 240),
            new Map.EdgeDef(IslandNodeId.Market, IslandNodeId.House1, 180),
            new Map.EdgeDef(IslandNodeId.Market, IslandNodeId.House2, 180),
            new Map.EdgeDef(IslandNodeId.Market, IslandNodeId.House3, 600),
            new Map.EdgeDef(IslandNodeId.Tavern, IslandNodeId.House1, 180),
            new Map.EdgeDef(IslandNodeId.Tavern, IslandNodeId.House2, 180),
            new Map.EdgeDef(IslandNodeId.House1, IslandNodeId.House2, 180),
            new Map.EdgeDef(IslandNodeId.House2, IslandNodeId.House3, 180),
        };
    }

    /// <summary>「default」スケジュールの実定義（デモ用）。時刻は tick（1 tick = 1 ゲーム秒）で指定。</summary>
    public static ScheduleDefinition CreateDefaultSchedule()
    {
        const long T = 60L; // 1 分 = 60 tick
        var entries = new List<ScheduleEntry>
        {
            new ScheduleEntry(0 * T, 6 * 60 * T, ScheduleDestination.Home, -1, ActivityType.Idle, 0, false),
            new ScheduleEntry(6 * 60 * T, 8 * 60 * T, ScheduleDestination.Home, -1, ActivityType.Idle, 0, false),
            new ScheduleEntry(8 * 60 * T, 12 * 60 * T, ScheduleDestination.Work, -1, ActivityType.Work, 1, true),
            new ScheduleEntry(12 * 60 * T, 13 * 60 * T, ScheduleDestination.Leisure, -1, ActivityType.Idle, 0, true),
            new ScheduleEntry(13 * 60 * T, 17 * 60 * T, ScheduleDestination.Work, -1, ActivityType.Work, 1, true),
            new ScheduleEntry(17 * 60 * T, 20 * 60 * T, ScheduleDestination.Leisure, -1, ActivityType.Idle, 0, true),
            new ScheduleEntry(20 * 60 * T, Constances.TicksPerGameDay, ScheduleDestination.Home, -1, ActivityType.Idle, 0, false),
        };
        return new ScheduleDefinition("default", entries);
    }
}
}
