using System;

/// <summary>
/// シム内イベントの購読・発行。シーンに依存しない。
/// WorldEvent を発行する Publish API を提供。EventLog への追加は呼び出し元（WorldState）が行う。
/// </summary>
public static class EventBus
{
    /// <summary>WorldEvent 発行時。観測・UI 用。</summary>
    public static event Action<WorldEvent> WorldEventPublished;

    /// <summary>WorldEvent を発行する。EventLog への追加は呼び出し元で行うこと。</summary>
    public static void Publish(WorldEvent ev)
    {
        WorldEventPublished?.Invoke(ev);
    }
}
