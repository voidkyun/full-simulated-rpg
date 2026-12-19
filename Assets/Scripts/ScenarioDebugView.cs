using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// デバッグ用UI。実行中の Scenario 状態（currentStepIndex, flags）と条件評価結果を表示する。Issue #42。
/// </summary>
public class ScenarioDebugView : MonoBehaviour
{
    [SerializeField] int _fontSize = 12;
    [SerializeField] float _width = 380f;
    [SerializeField] float _lineHeight = 18f;
    [SerializeField] int _maxConditionLines = 12;

    Texture2D _bgTexture;

    void OnGUI()
    {
        var runner = Object.FindFirstObjectByType<GameRunner>();
        var world = runner?.WorldState;
        var engine = runner?.ScenarioEngine;
        if (world?.Scenarios == null || world.Scenarios.Count == 0)
            return;

        if (_bgTexture == null)
        {
            _bgTexture = new Texture2D(2, 2);
            var c = new Color(0.1f, 0.1f, 0.2f, 0.9f);
            _bgTexture.SetPixel(0, 0, c);
            _bgTexture.SetPixel(1, 0, c);
            _bgTexture.SetPixel(0, 1, c);
            _bgTexture.SetPixel(1, 1, c);
            _bgTexture.Apply();
        }

        var style = new GUIStyle(GUI.skin.box)
        {
            alignment = TextAnchor.UpperLeft,
            fontSize = Mathf.Max(10, _fontSize),
            wordWrap = false,
            padding = new RectOffset(6, 6, 6, 6)
        };
        style.normal.textColor = Color.white;
        style.normal.background = _bgTexture;

        var lines = new List<string>();
        long tick = world.ClockTick;
        string timeStr = Constances.TickToTimeString(tick);
        lines.Add("[Scenario Debug] tick=" + tick + " time=" + timeStr);
        foreach (var kv in world.Scenarios.OrderBy(x => x.Key))
        {
            string key = kv.Key;
            var rt = kv.Value;
            if (rt == null) continue;
            lines.Add("");
            lines.Add("■ " + key);
            lines.Add("  step=" + rt.CurrentStepIndex + " stepEntered=" + rt.StepEnteredTick);
            string flagsStr = rt.Flags != null && rt.Flags.Count > 0
                ? string.Join(", ", rt.Flags.OrderBy(f => f))
                : "(none)";
            lines.Add("  flags: " + flagsStr);

            if (engine != null)
            {
                var details = engine.GetConditionEvaluationDetails(world, key);
                if (details != null && details.Count > 0)
                {
                    int showCount = Mathf.Min(details.Count, _maxConditionLines);
                    for (int i = 0; i < showCount; i++)
                    {
                        var d = details[i];
                        string mark = d.Result ? "[OK]" : "[NG]";
                        lines.Add("  " + mark + " " + d.Label);
                    }
                    if (details.Count > _maxConditionLines)
                        lines.Add("  ... +" + (details.Count - _maxConditionLines));
                }
            }
        }

        float h = _lineHeight * lines.Count + 12f;
        float x = Mathf.Max(8f, Screen.width - _width - 8f);
        var area = new Rect(x, 8f, _width, Mathf.Min(h, Screen.height - 16f));
        var text = string.Join("\n", lines);
        GUI.Box(area, "");
        GUI.Label(area, text, style);
    }

    void OnDestroy()
    {
        if (_bgTexture != null)
        {
            Destroy(_bgTexture);
            _bgTexture = null;
        }
    }
}
