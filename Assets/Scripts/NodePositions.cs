using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ノード ID と NavMesh 上のワールド座標の対応表。
/// シムは論理ノードのみ持つため、Unity 側で NodeId → Vector3 を設定する。
/// インスペクタまたはコードで NodePositions を設定し、EntityView が参照する。
/// </summary>
public class NodePositions : MonoBehaviour
{
    /// <summary>NodeId.Value → ワールド座標。デモの島マップでは demo のノード ID と対応させる。</summary>
    [SerializeField] List<NodePositionEntry> _entries = new List<NodePositionEntry>();

    Dictionary<int, Vector3> _map;

    /// <summary>NodeId に対応するワールド座標を返す。未登録の場合は null。</summary>
    public Vector3? GetPosition(int nodeId)
    {
        BuildMapIfNeeded();
        return _map != null && _map.TryGetValue(nodeId, out var pos) ? pos : (Vector3?)null;
    }

    /// <summary>全ノードの座標マップ（読取専用）。</summary>
    public IReadOnlyDictionary<int, Vector3> GetAllPositions()
    {
        BuildMapIfNeeded();
        return _map;
    }

    void BuildMapIfNeeded()
    {
        if (_map != null)
            return;
        _map = new Dictionary<int, Vector3>();
        if (_entries == null)
            return;
        foreach (var e in _entries)
        {
            if (e == null)
                continue;
            _map[e.NodeId] = e.WorldPosition;
        }
    }

    void OnValidate()
    {
        _map = null;
    }

    [System.Serializable]
    public class NodePositionEntry
    {
        public int NodeId;
        public Vector3 WorldPosition;
    }
}
