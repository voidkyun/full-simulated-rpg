using UnityEngine;

/// <summary>
/// シナリオランタイムのフラグ集合にフラグを 1 つ追加するアクション（アセット定義、Issue #57）。
/// </summary>
[CreateAssetMenu(fileName = "SetFlagAction", menuName = "Sim/Actions/SetFlagAction", order = 1)]
public class SetFlagActionSO : ActionBase
{
    [SerializeField] string _flagName = "";

    public override void Execute(WorldState world, ScenarioRuntimeState runtime)
    {
        if (runtime == null) return;
        if (string.IsNullOrEmpty(_flagName)) return;
        if (runtime.Flags == null)
            runtime.Flags = new System.Collections.Generic.HashSet<string>();
        runtime.Flags.Add(_flagName);
    }
}
