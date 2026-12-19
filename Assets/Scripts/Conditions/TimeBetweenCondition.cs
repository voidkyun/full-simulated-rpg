using System;

/// <summary>
/// 現在のゲーム内「その日の分」（0～1439）が [startMin, endMin) の範囲にあるか。
/// </summary>
public sealed class TimeBetweenCondition : ICondition
{
    public int StartMin { get; }
    public int EndMin { get; }

    public TimeBetweenCondition(int startMin, int endMin)
    {
        StartMin = startMin;
        EndMin = endMin;
    }

    /// <summary>
    /// 時:分で指定した範囲の TimeBetweenCondition を生成する。例: 9:00～9:20。
    /// </summary>
    public static TimeBetweenCondition FromHourMinute(int startHour, int startMinute, int endHour, int endMinute)
    {
        int startMin = Constances.MinuteOfDayFromHourMinute(startHour, startMinute);
        int endMin = Constances.MinuteOfDayFromHourMinute(endHour, endMinute);
        return new TimeBetweenCondition(startMin, endMin);
    }

    /// <summary>
    /// "HH:mm" 形式の文字列で指定した範囲の TimeBetweenCondition を生成する。例: "09:00"～"09:20"。
    /// </summary>
    public static TimeBetweenCondition FromTimeStrings(string startTime, string endTime)
    {
        if (string.IsNullOrEmpty(startTime))
            throw new ArgumentNullException(nameof(startTime));
        if (string.IsNullOrEmpty(endTime))
            throw new ArgumentNullException(nameof(endTime));
        ParseHourMinute(startTime, out var sh, out var sm);
        ParseHourMinute(endTime, out var eh, out var em);
        return FromHourMinute(sh, sm, eh, em);
    }

    static void ParseHourMinute(string time, out int hour, out int minute)
    {
        var parts = time.Split(':');
        if (parts.Length != 2)
            throw new FormatException("Time string must be HH:mm.");
        if (!int.TryParse(parts[0], out hour) || !int.TryParse(parts[1], out minute))
            throw new FormatException("Time string contains invalid hour or minute.");
    }

    public bool Evaluate(WorldState world, ScenarioRuntimeState runtime)
    {
        if (world == null) return false;
        int minute = Constances.MinuteOfDay(world.ClockTick);
        if (StartMin <= EndMin)
            return minute >= StartMin && minute < EndMin;
        // 日をまたぐ場合（例: 22:00～06:00）
        return minute >= StartMin || minute < EndMin;
    }
}
