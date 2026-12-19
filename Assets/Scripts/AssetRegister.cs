using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 地形・キャラクター・ノード座標などを登録し、エディタから空シーンを生成するためのアセット。
/// Create > AssetRegister で作成し、Setup > Generate Scene from AssetRegister でワンクリック生成。
/// </summary>
[CreateAssetMenu(fileName = "AssetRegister", menuName = "AssetRegister", order = 0)]
public class AssetRegister : ScriptableObject
{
    [Header("地形・レベル")]
    [Tooltip("空シーンに配置する地形またはレベル用プレハブ（任意）。")]
    [SerializeField] GameObject _terrainOrLevelPrefab;

    [Header("EntityView")]
    [Tooltip("NavMeshAgent + EntityView を持つキャラクタープレハブ。")]
    [SerializeField] GameObject _characterPrefab;

    [Header("ノード座標")]
    [Tooltip("NodeId とワールド座標を登録する。デモの島マップでは demo のノード ID と対応させる。")]
    [SerializeField] List<NodePositionEntry> _nodePositionEntries = new List<NodePositionEntry>();

    /// <summary>地形・レベル用プレハブ（未設定可）。</summary>
    public GameObject TerrainOrLevelPrefab => _terrainOrLevelPrefab;

    /// <summary>EntityView 用キャラクタープレハブ。</summary>
    public GameObject CharacterPrefab => _characterPrefab;

    /// <summary>ノード ID とワールド座標の一覧。</summary>
    public IReadOnlyList<NodePositionEntry> NodePositionEntries => _nodePositionEntries;

    [Serializable]
    public class NodePositionEntry
    {
        public int NodeId;
        public Vector3 WorldPosition;
    }
}
