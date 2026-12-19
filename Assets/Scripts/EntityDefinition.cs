using System;

/// <summary>
/// エンティティの陣営・役割。
/// </summary>
[Serializable]
public enum FactionRole
{
    Neutral,
    Citizen,
    Merchant,
    Guard,
    Visitor,
}

/// <summary>
/// エンティティの定義（名前・陣営・拠点・スケジュール参照など）。
/// シーンに依存しない世界状態の一部として保持する。
/// </summary>
[Serializable]
public class EntityDefinition
{
    /// <summary>表示名。</summary>
    public string Name;

    /// <summary>見た目解決用のアーキタイプキー。EntityVisualDefinition の ArchetypeKey と一致するとその Prefab が使われる。空の場合は entityId のみでマッチする。</summary>
    public string ArchetypeKey;

    /// <summary>陣営・役割。</summary>
    public FactionRole FactionRole;

    /// <summary>自宅ノード ID。</summary>
    public NodeId HomeNode;

    /// <summary>仕事場ノード ID（なしは NodeId.None）。</summary>
    public NodeId WorkNode;

    /// <summary>余暇で向かうノード ID（なしは NodeId.None）。</summary>
    public NodeId LeisureNode;

    /// <summary>スケジュール参照。WorldState.Schedules のキー。EntityDefinition と ScheduleDefinition は独立に定義し、エンティティはこの名前で使用するスケジュールを参照する。</summary>
    public string ScheduleRef;

    public EntityDefinition() { }

    public EntityDefinition(
        string name,
        FactionRole factionRole,
        NodeId homeNode,
        NodeId workNode = default,
        NodeId leisureNode = default,
        string scheduleRef = null,
        string archetypeKey = null)
    {
        Name = name ?? "";
        ArchetypeKey = archetypeKey ?? "";
        FactionRole = factionRole;
        HomeNode = homeNode;
        WorkNode = workNode;
        LeisureNode = leisureNode;
        ScheduleRef = scheduleRef ?? "";
    }
}
