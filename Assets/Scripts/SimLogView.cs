using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// EventBus の WorldEvent を購読し、画面上にログを表示する。デバッグ用。
/// </summary>
public class SimLogView : MonoBehaviour
{
    [SerializeField] int _maxLines = 40;
    [SerializeField] bool _alsoLogToConsole = true;
    [SerializeField] int _fontSize = 14;
    [SerializeField] float _width = 520f;
    [SerializeField] float _lineHeight = 20f;

    readonly List<string> _lines = new List<string>();
    Texture2D _bgTexture;

    void OnEnable()
    {
        EventBus.WorldEventPublished += OnWorldEvent;
    }

    void OnDisable()
    {
        EventBus.WorldEventPublished -= OnWorldEvent;
    }

    void OnWorldEvent(WorldEvent ev)
    {
        var s = ev.ToString();
        _lines.Add(s);
        while (_lines.Count > _maxLines)
            _lines.RemoveAt(0);
        if (_alsoLogToConsole)
            Debug.Log($"[Sim] {s}");
    }

    void OnGUI()
    {
        if (_lines.Count == 0)
            return;

        if (_bgTexture == null)
        {
            _bgTexture = new Texture2D(2, 2);
            var c = new Color(0f, 0f, 0f, 0.85f);
            _bgTexture.SetPixel(0, 0, c);
            _bgTexture.SetPixel(1, 0, c);
            _bgTexture.SetPixel(0, 1, c);
            _bgTexture.SetPixel(1, 1, c);
            _bgTexture.Apply();
        }

        var style = new GUIStyle(GUI.skin.box)
        {
            alignment = TextAnchor.LowerLeft,
            fontSize = Mathf.Max(10, _fontSize),
            wordWrap = false,
            padding = new RectOffset(8, 8, 8, 8)
        };
        style.normal.textColor = Color.white;
        style.normal.background = _bgTexture;

        float h = _lineHeight * _lines.Count + 16f;
        var area = new Rect(8f, 8f, _width, Mathf.Min(h, Screen.height - 16f));
        var text = string.Join("\n", _lines);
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
