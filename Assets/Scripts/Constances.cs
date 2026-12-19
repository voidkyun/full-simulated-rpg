using System.Collections.Generic;

/// <summary>
/// ゲーム内の汎用定数（時刻・tick）。マップ・エンティティ・スケジュールの定義は demo/ に分離（Issue #41）。
/// </summary>
public static class Constances
{
    /// <summary>ゲーム内 1 tick あたりの秒数。WorldClock はこの値でゲーム時刻を進める。</summary>
    public const double GameDeltaTimePerTick = 1.0 / 60.0;

    /// <summary>1 ゲーム日あたりの tick 数。24*60*60 = 86400。</summary>
    public const int TicksPerGameDay = 24 * 60 * 60;

    /// <summary>1 ゲーム日あたりの分数。24*60 = 1440。</summary>
    public const int MinutesPerGameDay = 24 * 60;

    /// <summary>指定 tick における「その日の何分目か」（0～1439）。</summary>
    public static int MinuteOfDay(long clockTick)
    {
        var sec = (long)(clockTick % TicksPerGameDay);
        if (sec < 0)
            sec += TicksPerGameDay;
        return (int)(sec / 60);
    }

    /// <summary>指定 tick が属するゲーム日の開始 tick。</summary>
    public static long DayStartTick(long clockTick)
    {
        if (clockTick >= 0)
            return (clockTick / TicksPerGameDay) * TicksPerGameDay;
        return ((clockTick + 1) / TicksPerGameDay - 1) * TicksPerGameDay;
    }

    /// <summary>時:分を「その日の何分目か」（0～1439）に変換する。</summary>
    public static int MinuteOfDayFromHourMinute(int hour, int minute)
    {
        if (hour < 0 || hour >= 24)
            throw new System.ArgumentOutOfRangeException(nameof(hour), "hour must be 0-23.");
        if (minute < 0 || minute >= 60)
            throw new System.ArgumentOutOfRangeException(nameof(minute), "minute must be 0-59.");
        return hour * 60 + minute;
    }

    /// <summary>「その日の何分目か」（0～1439）を時:分に変換する。</summary>
    public static void HourMinuteFromMinuteOfDay(int minuteOfDay, out int hour, out int minute)
    {
        int m = minuteOfDay % MinutesPerGameDay;
        if (m < 0)
            m += MinutesPerGameDay;
        hour = m / 60;
        minute = m % 60;
    }

    /// <summary>時:分:秒をゲーム内 tick（その日の先頭からの tick）に変換する。24:00:00 は TicksPerGameDay（日末）を返す。</summary>
    public static long TimeOfDayToTick(int hour, int minute, int second = 0)
    {
        if (hour == 24 && minute == 0 && second == 0)
            return TicksPerGameDay;
        if (hour < 0 || hour >= 24)
            throw new System.ArgumentOutOfRangeException(nameof(hour), "hour must be 0-23 (or 24:00:00 for end of day).");
        if (minute < 0 || minute >= 60)
            throw new System.ArgumentOutOfRangeException(nameof(minute), "minute must be 0-59.");
        if (second < 0 || second >= 60)
            throw new System.ArgumentOutOfRangeException(nameof(second), "second must be 0-59.");
        long seconds = ((long)hour * 60L + minute) * 60L + second;
        if (seconds >= TicksPerGameDay)
            seconds = TicksPerGameDay - 1;
        return seconds;
    }

    /// <summary>tick から「時:分:秒」（0:00:00～23:59:59）の各成分を取得する。</summary>
    public static void TimeOfDayFromTick(long clockTick, out int hour, out int minute, out int second)
    {
        long dayStart = DayStartTick(clockTick);
        long secOfDay = clockTick - dayStart;
        secOfDay %= TicksPerGameDay;
        if (secOfDay < 0)
            secOfDay += TicksPerGameDay;
        hour = (int)(secOfDay / 3600);
        minute = (int)((secOfDay % 3600) / 60);
        second = (int)(secOfDay % 60);
    }

    /// <summary>tick を「HH:mm」または「HH:mm:ss」の文字列に変換する（デバッグ表示用）。</summary>
    public static string TickToTimeString(long clockTick)
    {
        TimeOfDayFromTick(clockTick, out var hour, out var minute, out var second);
        if (second == 0)
            return string.Format("{0:00}:{1:00}", hour, minute);
        return string.Format("{0:00}:{1:00}:{2:00}", hour, minute, second);
    }

    /// <summary>"HH:mm" または "HH:mm:ss" の文字列をその日の先頭からの tick に変換する。24:00 または 24:00:00 は日末（TicksPerGameDay）を返す。</summary>
    public static long TimeStringToTick(string time)
    {
        if (string.IsNullOrEmpty(time))
            throw new System.ArgumentNullException(nameof(time));
        var parts = time.Trim().Split(':');
        if (parts.Length < 2 || parts.Length > 3)
            throw new System.FormatException("Time string must be HH:mm or HH:mm:ss.");
        if (!int.TryParse(parts[0], out var hour) ||
            !int.TryParse(parts[1], out var minute))
            throw new System.FormatException("Time string contains invalid hour or minute.");
        int second = 0;
        if (parts.Length == 3)
        {
            if (!int.TryParse(parts[2], out second))
                throw new System.FormatException("Time string contains invalid second.");
        }
        if (hour == 24 && minute == 0 && second == 0)
            return TicksPerGameDay;
        return TimeOfDayToTick(hour, minute, second);
    }

    /// <summary>「その日の分」（0～1439）を "HH:mm" 形式の文字列に変換する。</summary>
    public static string MinuteOfDayToTimeString(int minuteOfDay)
    {
        HourMinuteFromMinuteOfDay(minuteOfDay, out var hour, out var minute);
        return string.Format("{0:00}:{1:00}", hour, minute);
    }

    /// <summary>"HH:mm" または "HH:mm:ss" を「その日の分」（0～1439）に変換する。秒は切り捨て。</summary>
    public static int MinuteOfDayFromTimeString(string time)
    {
        var tick = TimeStringToTick(time);
        return (int)(tick / 60);
    }

    /// <summary>「その日の分」（0～1439）を "HH:mm:ss" 形式の文字列に変換する（秒は 00）。</summary>
    public static string MinuteOfDayToTimeStringWithSeconds(int minuteOfDay)
    {
        return MinuteOfDayToTimeString(minuteOfDay) + ":00";
    }

    /// <summary>その日の tick（0 ～ TicksPerGameDay）を "HH:mm:ss" 形式の文字列に変換する。86400 は "24:00:00"。</summary>
    public static string TickOfDayToTimeString(long tickOfDay)
    {
        if (tickOfDay >= TicksPerGameDay)
            return "24:00:00";
        var t = tickOfDay % TicksPerGameDay;
        if (t < 0)
            t += TicksPerGameDay;
        int hour = (int)(t / 3600);
        int minute = (int)((t % 3600) / 60);
        int second = (int)(t % 60);
        return string.Format("{0:00}:{1:00}:{2:00}", hour, minute, second);
    }
}
