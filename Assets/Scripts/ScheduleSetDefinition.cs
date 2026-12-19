using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// スケジュール定義の集合。ScenePackage から参照し、WorldState.Schedules に登録する（Issue #57）。
/// </summary>
[CreateAssetMenu(fileName = "ScheduleSetDefinition", menuName = "Sim/ScheduleSetDefinition", order = 2)]
public class ScheduleSetDefinition : ScriptableObject
{
    [SerializeField] List<ScheduleDefinition> _schedules = new List<ScheduleDefinition>();

    /// <summary>登録するスケジュール一覧。Name をキーに WorldState.Schedules へ登録される。</summary>
    public IReadOnlyList<ScheduleDefinition> Schedules => _schedules ?? new List<ScheduleDefinition>();
}
