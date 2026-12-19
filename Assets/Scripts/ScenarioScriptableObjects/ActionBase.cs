using UnityEngine;

/// <summary>
/// シナリオアクションの ScriptableObject 基底。アセットでアクションを定義する（Issue #57）。
/// </summary>
public abstract class ActionBase : ScriptableObject, IScenarioAction
{
    public abstract void Execute(WorldState world, ScenarioRuntimeState runtime);
}
