using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// シナリオの進行状態。WorldState に保持し、セーブ/ロード・決定論対応に用いる。
/// </summary>
[Serializable]
public class ScenarioRuntimeState
{
    /// <summary>シナリオ識別キー。</summary>
    public string ScenarioKey;

    /// <summary>現在のステップインデックス。</summary>
    public int CurrentStepIndex;

    /// <summary>現在ステップに入った tick。</summary>
    public int StepEnteredTick;

    /// <summary>同一 tick 内の多重発火防止用。この tick で既にアクションを実行した場合は ClockTick と一致。</summary>
    public long LastFiredTick = -1;

    /// <summary>整数変数（最小でOK）。</summary>
    public Dictionary<string, int> IntVars;

    /// <summary>フラグ集合。</summary>
    public HashSet<string> Flags;

    public ScenarioRuntimeState()
    {
        IntVars = new Dictionary<string, int>();
        Flags = new HashSet<string>();
    }

    public ScenarioRuntimeState(string scenarioKey, int currentStepIndex = 0, int stepEnteredTick = 0)
    {
        ScenarioKey = scenarioKey ?? "";
        CurrentStepIndex = currentStepIndex;
        StepEnteredTick = stepEnteredTick;
        IntVars = new Dictionary<string, int>();
        Flags = new HashSet<string>();
    }

    /// <summary>
    /// JsonUtility 用のシリアライズ可能なスナップショット。
    /// Dictionary/HashSet は配列に展開して保存する。
    /// </summary>
    [Serializable]
    public class Snapshot
    {
        public string ScenarioKey;
        public int CurrentStepIndex;
        public int StepEnteredTick;
        public long LastFiredTick;
        public string[] IntVarKeys;
        public int[] IntVarValues;
        public string[] FlagNames;

        public static Snapshot From(ScenarioRuntimeState state)
        {
            if (state == null) return null;
            var keys = state.IntVars?.Keys.ToArray() ?? Array.Empty<string>();
            var vals = keys.Select(k => state.IntVars[k]).ToArray();
            var flags = state.Flags?.ToArray() ?? Array.Empty<string>();
            return new Snapshot
            {
                ScenarioKey = state.ScenarioKey,
                CurrentStepIndex = state.CurrentStepIndex,
                StepEnteredTick = state.StepEnteredTick,
                LastFiredTick = state.LastFiredTick,
                IntVarKeys = keys.Length > 0 ? keys : null,
                IntVarValues = vals.Length > 0 ? vals : null,
                FlagNames = flags.Length > 0 ? flags : null
            };
        }

        public ScenarioRuntimeState ToRuntimeState()
        {
            var s = new ScenarioRuntimeState(ScenarioKey, CurrentStepIndex, StepEnteredTick);
            s.LastFiredTick = LastFiredTick;
            if (IntVarKeys != null && IntVarValues != null)
            {
                int n = Math.Min(IntVarKeys.Length, IntVarValues.Length);
                for (int i = 0; i < n; i++)
                    s.IntVars[IntVarKeys[i]] = IntVarValues[i];
            }
            if (FlagNames != null)
            {
                foreach (var f in FlagNames)
                    s.Flags.Add(f);
            }
            return s;
        }
    }
}
