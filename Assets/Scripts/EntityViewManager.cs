using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// EntityId → EntityView（GameObject）の紐付けと、WorldState に基づく見た目の同期を行う。
/// シムの targetNode/CurrentNode へ EntityView が追従する（NavMesh 補間・ワープ補正）。
/// View 生成は EntityVisualDefinition のデータに基づき Prefab を解決する（EntityDefinition.ArchetypeKey）。
/// 定義が無いエンティティはシリンダーで表示する。
/// </summary>
public class EntityViewManager : MonoBehaviour
{
    [SerializeField] WorldState _worldState;
    [SerializeField] NodePositions _nodePositions;

    List<EntityVisualDefinition> _visualDefinitions = new List<EntityVisualDefinition>();
    readonly Dictionary<EntityId, EntityView> _viewsByEntityId = new Dictionary<EntityId, EntityView>();

    /// <summary>WorldState（シムの単一ソース）。未設定の場合は同期しない。</summary>
    public WorldState WorldState
    {
        get => _worldState;
        set => _worldState = value;
    }

    /// <summary>NodeId → ワールド座標。未設定の場合は SetDestination できない。</summary>
    public NodePositions NodePositions
    {
        get => _nodePositions;
        set => _nodePositions = value;
    }

    /// <summary>見た目定義群を設定する。ScenePackage から渡す。ArchetypeKey で Prefab を解決する。</summary>
    public void SetVisualDefinitions(IReadOnlyList<EntityVisualDefinition> definitions)
    {
        _visualDefinitions.Clear();
        if (definitions != null)
        {
            foreach (var d in definitions)
            {
                if (d != null && d.Prefab != null)
                    _visualDefinitions.Add(d);
            }
        }
    }

    /// <summary>EntityId に対応する EntityView を返す。いなければ null。</summary>
    public EntityView GetView(EntityId entityId)
    {
        return _viewsByEntityId.TryGetValue(entityId, out var view) ? view : null;
    }

    /// <summary>全 EntityView を列挙する。</summary>
    public IReadOnlyDictionary<EntityId, EntityView> AllViews => _viewsByEntityId;

    /// <summary>シーンに有効な NavMesh が存在するか。</summary>
    static bool HasValidNavMesh()
    {
        return NavMesh.SamplePosition(Vector3.zero, out _, 1000f, NavMesh.AllAreas);
    }

    /// <summary>
    /// WorldState の Defs/States に合わせて View を生成し、EntityId を割り当てる。
    /// 使用する Prefab は EntityVisualDefinition の ArchetypeKey で解決。定義が無いエンティティはシリンダーで表示する。
    /// </summary>
    public void SpawnViewsFromWorldState()
    {
        if (_worldState == null)
            return;

        if (!HasValidNavMesh())
        {
            Debug.LogWarning("NavMesh がありません。EntityView をスポーンしません。Window > AI > Navigation で Bake してから再生してください。");
            return;
        }

        foreach (var kv in _worldState.States)
        {
            var eid = kv.Key;
            if (_viewsByEntityId.ContainsKey(eid))
                continue;

            var visualDef = ResolveVisualDefinition(eid);
            GameObject go;
            if (visualDef != null && visualDef.Prefab != null)
            {
                go = Instantiate(visualDef.Prefab, transform);
            }
            else
            {
                go = CreateDefaultCylinderView();
                go.transform.SetParent(transform);
            }

            var view = go.GetComponent<EntityView>();
            if (view == null)
                view = go.AddComponent<EntityView>();
            view.EntityId = eid;
            if (visualDef != null)
            {
                view.SetActivityStateParamName(visualDef.ActivityStateParamName);
                if (visualDef.AnimatorController != null)
                {
                    var anim = go.GetComponentInChildren<Animator>();
                    if (anim != null)
                        anim.runtimeAnimatorController = visualDef.AnimatorController;
                }
            }
            if (_worldState.Defs.TryGetValue(eid, out var def))
                view.SetDisplayName(def.Name);
            _viewsByEntityId[eid] = view;
        }
    }

    /// <summary>見た目定義が無いエンティティ用のデフォルト View（シリンダー）を生成する。</summary>
    static GameObject CreateDefaultCylinderView()
    {
        var cylinder = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        cylinder.name = "DefaultEntityView";
        cylinder.transform.position = new Vector3(0f, 1f, 0f);
        cylinder.AddComponent<NavMeshAgent>();
        cylinder.AddComponent<EntityView>();
        return cylinder;
    }

    /// <summary>EntityDefinition.ArchetypeKey から使う EntityVisualDefinition を解決する。一致が無い場合は ArchetypeKey が空の定義（デフォルト）、それも無ければ null。</summary>
    EntityVisualDefinition ResolveVisualDefinition(EntityId eid)
    {
        if (_visualDefinitions == null || _visualDefinitions.Count == 0)
            return null;

        var def = _worldState != null && _worldState.Defs.TryGetValue(eid, out var entityDef) ? entityDef : null;
        var archetypeKey = def?.ArchetypeKey ?? "";

        if (!string.IsNullOrEmpty(archetypeKey))
        {
            foreach (var v in _visualDefinitions)
            {
                if (v != null && v.MatchesArchetypeKey(archetypeKey))
                    return v;
            }
        }
        foreach (var v in _visualDefinitions)
        {
            if (v != null && v.Prefab != null && string.IsNullOrEmpty(v.ArchetypeKey))
                return v;
        }
        return null;
    }

    /// <summary>
    /// 全 EntityView をシムの状態に同期する（SetDestination / Warp）。
    /// Update で呼ぶか、WorldClock の OnTick の後で呼ぶ。
    /// </summary>
    public void SyncAllViews()
    {
        if (_worldState == null || _nodePositions == null)
            return;

        foreach (var kv in _viewsByEntityId)
        {
            var eid = kv.Key;
            var view = kv.Value;
            if (view == null)
                continue;
            if (!_worldState.States.TryGetValue(eid, out var state))
                continue;
            view.SyncToSim(state, _nodePositions);
        }
    }

    void Update()
    {
        SyncAllViews();
    }
}
