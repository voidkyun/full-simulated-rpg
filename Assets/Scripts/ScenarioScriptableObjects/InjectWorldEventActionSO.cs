using UnityEngine;

/// <summary>
/// WorldState.InjectEvent で WorldEvent を発生させるアクション（アセット定義、Issue #57）。
/// </summary>
[CreateAssetMenu(fileName = "InjectWorldEventAction", menuName = "Sim/Actions/InjectWorldEventAction", order = 0)]
public class InjectWorldEventActionSO : ActionBase
{
    [SerializeField] WorldEventType _type = WorldEventType.ArgumentStarted;
    [SerializeField] int _actorId;
    [SerializeField] int _targetId;
    [SerializeField] int _nodeId;
    [SerializeField] string _payload = "";

    public override void Execute(WorldState world, ScenarioRuntimeState runtime)
    {
        if (world == null) return;
        world.InjectEvent(_type, _actorId, _targetId, _nodeId, _payload ?? "");
    }
}
