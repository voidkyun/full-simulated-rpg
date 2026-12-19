using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// シムの Entity に対応する見た目（GameObject）。
/// EntityId を保持し、WorldState の targetNode/CurrentNode に追従する。
/// 移動中は TotalTicks/SecondsPerTick からスピードを算出して補間し、
/// シミュレーション補間位置とのずれが閾値を超えたときのみ Warp で補正する。
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class EntityView : MonoBehaviour
{
    [SerializeField] int _entityIdValue;
    [SerializeField] float _warpDistanceThreshold = 3f;
    [SerializeField] float _destinationUpdateInterval = 0.2f;

    NavMeshAgent _agent;
    float _lastDestinationUpdate;
    int _lastTargetNodeId = -1;
    float _defaultSpeed;
    Animator _animator;
    string _activityStateParamName = "ActivityState";
    int _activityStateParamId = Animator.StringToHash("ActivityState");

    /// <summary>この View が表示する Entity の ID。</summary>
    public EntityId EntityId
    {
        get => new EntityId(_entityIdValue);
        set => _entityIdValue = value.Value;
    }

    /// <summary>ズレがこの距離を超えたら Warp で補正する。</summary>
    public float WarpDistanceThreshold
    {
        get => _warpDistanceThreshold;
        set => _warpDistanceThreshold = value;
    }

    /// <summary>ActivityType を渡す Animator の Int パラメータ名を設定する。EntityVisualDefinition から渡す（データ駆動）。</summary>
    public void SetActivityStateParamName(string paramName)
    {
        _activityStateParamName = string.IsNullOrEmpty(paramName) ? "ActivityState" : paramName;
        _activityStateParamId = Animator.StringToHash(_activityStateParamName);
    }

    void Awake()
    {
        _agent = GetComponent<NavMeshAgent>();
        _defaultSpeed = _agent != null ? _agent.speed : 3.5f;
        _animator = GetComponentInChildren<Animator>();
    }

    /// <summary>
    /// シムの targetNode（移動中なら次のノード、そうでなければ CurrentNode）のワールド座標へ
    /// SetDestination する。移動中は GetEdgeWeightTicks（TotalTicks）と SecondsPerTick からスピードを算出し、
    /// ワープは「シミュレーション上の補間位置とのずれが閾値を超えたとき」のみ行う。
    /// </summary>
    public void SyncToSim(
        EntityState state,
        NodePositions nodePositions)
    {
        if (nodePositions == null || state == null)
            return;

        int targetNodeId = state.CurrentNode.Value;
        if (state.MoveState != null)
            targetNodeId = state.MoveState.ToNode.Value;

        var targetPos = nodePositions.GetPosition(targetNodeId);
        if (!targetPos.HasValue)
            return;

        var worldPos = targetPos.Value;

        // シミュレーション上の補間位置（移動中は From→To の progress、そうでなければ現在ノード）
        Vector3 simPosition = worldPos;
        if (state.MoveState != null)
        {
            var fromPos = nodePositions.GetPosition(state.MoveState.FromNode.Value);
            var toPos = nodePositions.GetPosition(state.MoveState.ToNode.Value);
            if (fromPos.HasValue && toPos.HasValue && state.MoveState.TotalTicks > 0)
            {
                float progress = (state.MoveState.TotalTicks - state.MoveState.RemainingTicks) / (float)state.MoveState.TotalTicks;
                progress = Mathf.Clamp01(progress);
                simPosition = Vector3.Lerp(fromPos.Value, toPos.Value, progress);

                // その辺を渡る実時間に合わせて NavMeshAgent の speed を設定（TimeScale 考慮）
                var clock = WorldClock.Instance;
                if (clock != null)
                {
                    double realDurationSeconds = (state.MoveState.TotalTicks * clock.SecondsPerTick) / clock.TimeScale;
                    if (realDurationSeconds > 1e-6)
                    {
                        var fromFlat = fromPos.Value;
                        var toFlat = toPos.Value;
                        fromFlat.y = 0f;
                        toFlat.y = 0f;
                        float distance = Vector3.Distance(fromFlat, toFlat);
                        if (_agent.isOnNavMesh)
                            _agent.speed = distance / (float)realDurationSeconds;
                    }
                }
            }
        }
        else if (_agent.isOnNavMesh)
        {
            _agent.speed = _defaultSpeed;
        }

        // ズレが閾値を超えたときのみ Warp（補間位置とのずれ補正）
        var diff = transform.position - simPosition;
        diff.y = 0f;
        if (diff.sqrMagnitude > _warpDistanceThreshold * _warpDistanceThreshold)
        {
            if (_agent.isOnNavMesh)
                _agent.Warp(simPosition);
            else
                transform.position = simPosition;
        }

        // 目的地の更新は間引き（NavMesh 負荷軽減）
        if (targetNodeId != _lastTargetNodeId || (Time.time - _lastDestinationUpdate) >= _destinationUpdateInterval)
        {
            _lastTargetNodeId = targetNodeId;
            _lastDestinationUpdate = Time.time;
            if (_agent.isOnNavMesh)
                _agent.SetDestination(worldPos);
        }

        // ActivityType → Animator パラメータ変換（データで指定したパラメータ名に反映）
        if (_animator != null && _animator.isActiveAndEnabled)
        {
            int activityInt = (int)(state.ActivityState);
            if (_animator.parameterCount > 0)
            {
                for (int i = 0; i < _animator.parameterCount; i++)
                {
                    var p = _animator.GetParameter(i);
                    if (p.name == _activityStateParamName && p.type == AnimatorControllerParameterType.Int)
                    {
                        _animator.SetInteger(_activityStateParamId, activityInt);
                        break;
                    }
                }
            }
        }
    }

    /// <summary>表示用の Entity 名を設定する（デバッグ・UI 用）。</summary>
    public void SetDisplayName(string name)
    {
        gameObject.name = string.IsNullOrEmpty(name) ? $"Entity_{_entityIdValue}" : name;
    }
}
