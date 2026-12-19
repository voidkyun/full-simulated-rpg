namespace Demo
{
/// <summary>
/// デモ用の WorldState 生成。10 体のエンティティと島マップ・default スケジュールを設定する（Issue #41 で Scripts から分離）。
/// </summary>
public static class DemoWorldStateFactory
{
    /// <summary>
    /// デモ用の 10 体エンティティを持つ WorldState を新規生成する。Map のデフォルトグラフが未設定なら設定する。
    /// </summary>
    public static WorldState CreateDemoWorldState(int rngSeed = 12345)
    {
        if (Map.GetIslandGraph() == null)
            Map.SetDefaultGraph(
                new Map.WaypointGraph(DemoConstances.IslandGraph.Nodes, DemoConstances.IslandGraph.Edges),
                DemoConstances.IslandGraph.Edges);
        var world = new WorldState { RngState = new RngState(rngSeed) };
        var names = new[] { "住民1", "住民2", "住民3", "商人", "衛兵", "船員", "旅人", "住人A", "住人B", "住人C" };
        var roles = new[]
        {
            FactionRole.Citizen, FactionRole.Citizen, FactionRole.Citizen,
            FactionRole.Merchant, FactionRole.Guard, FactionRole.Citizen,
            FactionRole.Visitor, FactionRole.Citizen, FactionRole.Citizen, FactionRole.Citizen
        };
        var homeNodes = new[]
        {
            DemoConstances.IslandNodeId.House1, DemoConstances.IslandNodeId.House1, DemoConstances.IslandNodeId.House2,
            DemoConstances.IslandNodeId.Market, DemoConstances.IslandNodeId.Office, DemoConstances.IslandNodeId.Port,
            DemoConstances.IslandNodeId.Tavern, DemoConstances.IslandNodeId.House3, DemoConstances.IslandNodeId.House2, DemoConstances.IslandNodeId.House3
        };
        for (int i = 0; i < 10; i++)
        {
            var eid = new EntityId(i);
            world.Defs[eid] = new EntityDefinition(
                names[i],
                roles[i],
                new NodeId(homeNodes[i]),
                new NodeId(DemoConstances.IslandNodeId.Market),
                new NodeId(DemoConstances.IslandNodeId.Tavern),
                "default");
            var state = new EntityState(new NodeId(homeNodes[i]), null, new ActivityStateData(ActivityType.Idle, 0));
            state.ScheduleRef = "default";
            world.States[eid] = state;
        }
        world.Schedules["default"] = DemoConstances.CreateDefaultSchedule();
        world.PropagationNodeIds = new[] { DemoConstances.IslandNodeId.Tavern, DemoConstances.IslandNodeId.Market };
        return world;
    }
}
}
