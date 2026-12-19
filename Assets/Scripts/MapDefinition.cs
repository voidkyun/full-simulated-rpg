using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// マップの定義データ。ノードと辺を保持し、Map に適用できる。
/// 噂伝播の対象ノードなど、シーンに固有のマップグラフに関する情報も持つ。
/// ScenePackage から参照され、1シーン分のマップ構成を表す。
/// </summary>
[CreateAssetMenu(fileName = "MapDefinition", menuName = "Sim/MapDefinition", order = 0)]
public class MapDefinition : ScriptableObject
{
    [SerializeField] Map.NodeDef[] _nodes = System.Array.Empty<Map.NodeDef>();
    [SerializeField] Map.EdgeDef[] _edges = System.Array.Empty<Map.EdgeDef>();
    [Tooltip("噂伝播の対象ノード ID。未設定の場合は伝播しない。")]
    [SerializeField] int[] _propagationNodeIds = System.Array.Empty<int>();

    /// <summary>ノード定義一覧。</summary>
    public IReadOnlyList<Map.NodeDef> Nodes => _nodes ?? System.Array.Empty<Map.NodeDef>();

    /// <summary>辺定義一覧。</summary>
    public IReadOnlyList<Map.EdgeDef> Edges => _edges ?? System.Array.Empty<Map.EdgeDef>();

    /// <summary>噂伝播の対象ノード ID。未設定時は空配列。</summary>
    public IReadOnlyList<int> PropagationNodeIds =>
        _propagationNodeIds ?? System.Array.Empty<int>();

    /// <summary>
    /// この定義を Map のデフォルトグラフとして適用する。
    /// WorldState 初期化前に呼ぶこと。
    /// </summary>
    public void ApplyToMap()
    {
        var nodes = Nodes;
        var edges = Edges;
        if (nodes.Count == 0 && edges.Count == 0)
        {
            Debug.LogWarning("MapDefinition: ノード・辺が空です。Map は適用されません。");
            return;
        }
        var graph = new Map.WaypointGraph(nodes, edges);
        Map.SetDefaultGraph(graph, edges);
    }
}
