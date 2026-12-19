using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 指定ノード上のエンティティに Intent を付与するアクション（アセット定義、Issue #57）。
/// </summary>
[CreateAssetMenu(fileName = "GiveIntentToEntitiesAtNodeAction", menuName = "Sim/Actions/GiveIntentToEntitiesAtNodeAction", order = 2)]
public class GiveIntentToEntitiesAtNodeActionSO : ActionBase
{
    [SerializeField] int _nodeId;
    [SerializeField] GoalType _goal = GoalType.Investigate;
    [SerializeField] int _targetNodeId;
    [SerializeField] int _priority = 10;
    [SerializeField] long _expiresDeltaTick = 30 * 60;
    [Tooltip("Intent 付与から除外する EntityId。複数は ExcludedEntityIds で指定。")]
    [SerializeField] int _excludedEntityId = -1;
    [SerializeField] List<int> _excludedEntityIds;

    public override void Execute(WorldState world, ScenarioRuntimeState runtime)
    {
        var template = new GiveIntentToEntitiesAtNodeAction.IntentTemplate
        {
            Goal = _goal,
            TargetNodeId = _targetNodeId,
            Priority = _priority,
            ExpiresDeltaTick = _expiresDeltaTick
        };
        var action = _excludedEntityIds != null && _excludedEntityIds.Count > 0
            ? new GiveIntentToEntitiesAtNodeAction(_nodeId, template, _excludedEntityIds)
            : new GiveIntentToEntitiesAtNodeAction(_nodeId, template, _excludedEntityId);
        action.Execute(world, runtime);
    }
}
