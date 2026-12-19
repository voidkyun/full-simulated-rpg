using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// NPC シミュレーション用のウェイポイントグラフと経路探索を提供する。
/// </summary>
public class Map
{
    /// <summary>
    /// ノード定義（ID と名前）。
    /// </summary>
    [Serializable]
    public struct NodeDef
    {
        public int Id;
        public string Name;

        public NodeDef(int id, string name)
        {
            Id = id;
            Name = name;
        }
    }

    /// <summary>
    /// 無向辺の定義。移動にかかる tick 数を重みとして持つ。
    /// </summary>
    [Serializable]
    public struct EdgeDef
    {
        public int From;
        public int To;
        /// <summary>移動にかかる tick 数（辺の重み）。</summary>
        public int WeightTicks;

        public EdgeDef(int from, int to, int weightTicks = 180)
        {
            From = from;
            To = to;
            WeightTicks = weightTicks;
        }
    }

    /// <summary>
    /// 重み付き隣接（隣接ノード ID と辺の重み tick 数）。
    /// </summary>
    private struct AdjEntry
    {
        public int To;
        public int WeightTicks;
        public AdjEntry(int to, int weightTicks) { To = to; WeightTicks = weightTicks; }
    }

    /// <summary>
    /// ウェイポイントグラフ。ノードと重み付き辺で構成され、始点→終点の最短経路（tick 数ベース）を取得できる。
    /// </summary>
    public class WaypointGraph
    {
        private readonly List<NodeDef> _nodes;
        private readonly Dictionary<int, List<AdjEntry>> _adjacency;

        public WaypointGraph(IReadOnlyList<NodeDef> nodes, IReadOnlyList<EdgeDef> edges)
        {
            _nodes = new List<NodeDef>(nodes);
            _adjacency = new Dictionary<int, List<AdjEntry>>();

            foreach (var n in _nodes)
                _adjacency[n.Id] = new List<AdjEntry>();

            foreach (var e in edges)
            {
                if (!_adjacency.ContainsKey(e.From)) _adjacency[e.From] = new List<AdjEntry>();
                if (!_adjacency.ContainsKey(e.To)) _adjacency[e.To] = new List<AdjEntry>();
                _adjacency[e.From].Add(new AdjEntry(e.To, e.WeightTicks));
                _adjacency[e.To].Add(new AdjEntry(e.From, e.WeightTicks));
            }
        }

        /// <summary>
        /// 始点から終点までの最短パスを取得する（Dijkstra、重みは移動 tick 数）。経路が存在しない場合は空リストを返す。
        /// </summary>
        /// <param name="startId">始点ノード ID</param>
        /// <param name="endId">終点ノード ID</param>
        /// <returns>始点→終点のノード ID の並び（始点と終点を含む）。経路なしの場合は空</returns>
        public IReadOnlyList<int> GetPath(int startId, int endId)
        {
            if (startId == endId)
                return new[] { startId };

            if (!_adjacency.ContainsKey(startId) || !_adjacency.ContainsKey(endId))
                return Array.Empty<int>();

            var dist = new Dictionary<int, long>();
            var prev = new Dictionary<int, int>();
            var done = new HashSet<int>();
            foreach (var n in _nodes)
                dist[n.Id] = long.MaxValue;
            dist[startId] = 0;
            prev[startId] = startId;

            while (done.Count < _nodes.Count)
            {
                int u = -1;
                long minDist = long.MaxValue;
                foreach (var n in _nodes)
                {
                    if (done.Contains(n.Id)) continue;
                    if (dist[n.Id] < minDist) { minDist = dist[n.Id]; u = n.Id; }
                }
                if (u < 0 || minDist == long.MaxValue || u == endId)
                    break;
                done.Add(u);
                foreach (var adj in _adjacency[u])
                {
                    long d = dist[u] + adj.WeightTicks;
                    if (d < dist[adj.To])
                    {
                        dist[adj.To] = d;
                        prev[adj.To] = u;
                    }
                }
            }

            if (!prev.ContainsKey(endId))
                return Array.Empty<int>();
            var path = new List<int>();
            for (var v = endId; v != startId; v = prev[v])
                path.Add(v);
            path.Add(startId);
            path.Reverse();
            return path;
        }

        /// <summary>
        /// ノード一覧を返す。
        /// </summary>
        public IReadOnlyList<NodeDef> Nodes => _nodes;
    }

    static WaypointGraph _defaultGraph;
    static IReadOnlyList<EdgeDef> _defaultEdges;

    /// <summary>経路探索に使うデフォルトグラフ。demo 等が設定する（Scripts はグラフ定義を持たない）。</summary>
    public static void SetDefaultGraph(WaypointGraph graph, IReadOnlyList<EdgeDef> edges = null)
    {
        _defaultGraph = graph;
        _defaultEdges = edges;
    }

    /// <summary>
    /// Pathfinder: デフォルトグラフを使って始点→終点のパスを取得する。グラフ未設定時は空を返す。
    /// </summary>
    public static IReadOnlyList<int> GetPath(int startId, int endId)
    {
        if (_defaultGraph == null)
            return System.Array.Empty<int>();
        return _defaultGraph.GetPath(startId, endId);
    }

    /// <summary>デフォルトグラフを取得する。未設定時は null。</summary>
    public static WaypointGraph GetIslandGraph()
    {
        return _defaultGraph;
    }

    /// <summary>
    /// 指定辺の移動 tick 数を返す。デフォルトグラフの辺を検索。未設定・見つからない場合は 0。
    /// </summary>
    public static int GetEdgeWeightTicks(int fromId, int toId)
    {
        if (_defaultEdges == null)
            return 0;
        foreach (var e in _defaultEdges)
        {
            if ((e.From == fromId && e.To == toId) || (e.From == toId && e.To == fromId))
                return e.WeightTicks;
        }
        return 0;
    }
}
