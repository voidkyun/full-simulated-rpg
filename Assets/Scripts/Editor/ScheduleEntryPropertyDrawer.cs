using UnityEngine;
using UnityEditor;

/// <summary>
/// ScheduleEntry の StartTick / EndTick をインスペクタで "HH:mm:ss" 形式で表示・編集する（1 tick = 1 ゲーム秒）。
/// </summary>
[CustomPropertyDrawer(typeof(ScheduleEntry))]
public class ScheduleEntryPropertyDrawer : PropertyDrawer
{
    const string StartTickName = "StartTick";
    const string EndTickName = "EndTick";

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        var startTick = property.FindPropertyRelative(StartTickName);
        var endTick = property.FindPropertyRelative(EndTickName);
        if (startTick == null || endTick == null)
            return EditorGUIUtility.singleLineHeight;

        var h = EditorGUIUtility.singleLineHeight * 2f; // Start / End の2行
        var p = property.Copy();
        var depth = p.depth;
        p.NextVisible(true);
        do
        {
            if (p.depth <= depth)
                break;
            if (p.name == StartTickName || p.name == EndTickName)
                continue;
            h += EditorGUI.GetPropertyHeight(p, true) + 2f;
        }
        while (p.NextVisible(false));
        return h + 4f;
    }

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        var startTickProp = property.FindPropertyRelative(StartTickName);
        var endTickProp = property.FindPropertyRelative(EndTickName);
        if (startTickProp == null || endTickProp == null)
        {
            EditorGUI.PropertyField(position, property, label, true);
            return;
        }

        var y = position.y;
        var lineH = EditorGUIUtility.singleLineHeight;

        EditorGUI.BeginProperty(position, label, property);

        // Start (HH:mm:ss)
        var startRect = new Rect(position.x, y, position.width, lineH);
        var startStr = Constances.TickOfDayToTimeString(startTickProp.longValue);
        EditorGUI.BeginChangeCheck();
        var newStartStr = EditorGUI.TextField(startRect, new GUIContent("開始", "HH:mm または HH:mm:ss（例: 09:00:00）。24:00:00 は不可。"), startStr);
        if (EditorGUI.EndChangeCheck() && TryParseTime(newStartStr, out var startTick))
        {
            startTickProp.longValue = startTick;
        }
        y += lineH + 2f;

        // End (HH:mm:ss)
        var endRect = new Rect(position.x, y, position.width, lineH);
        var endStr = Constances.TickOfDayToTimeString(endTickProp.longValue);
        EditorGUI.BeginChangeCheck();
        var newEndStr = EditorGUI.TextField(endRect, new GUIContent("終了", "HH:mm または HH:mm:ss。24:00 または 24:00:00 で日末。"), endStr);
        if (EditorGUI.EndChangeCheck() && TryParseTime(newEndStr, out var endTick))
        {
            endTickProp.longValue = endTick;
        }
        y += lineH + 4f;

        // 残りのフィールド（Destination, NodeId, ActivityType, Priority, CanBeInterrupted）
        var p = property.Copy();
        var depth = p.depth;
        p.NextVisible(true);
        do
        {
            if (p.depth <= depth)
                break;
            if (p.name == StartTickName || p.name == EndTickName)
                continue;
            var ph = EditorGUI.GetPropertyHeight(p, true);
            var pr = new Rect(position.x, y, position.width, ph);
            EditorGUI.PropertyField(pr, p, true);
            y += ph + 2f;
        }
        while (p.NextVisible(false));

        EditorGUI.EndProperty();
    }

    static bool TryParseTime(string s, out long tickOfDay)
    {
        tickOfDay = 0;
        if (string.IsNullOrWhiteSpace(s))
            return false;
        try
        {
            tickOfDay = Constances.TimeStringToTick(s.Trim());
            return true;
        }
        catch
        {
            return false;
        }
    }
}
