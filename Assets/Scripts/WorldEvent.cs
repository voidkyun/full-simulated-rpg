using System;
using System.Linq;

/// <summary>
/// 世界出来事。観測・デバッグ・噂・記憶の共通基盤。
/// id, tick, type, actor, target, node, payload を持つ。
/// </summary>
[Serializable]
public struct WorldEvent : IEquatable<WorldEvent>
{
    /// <summary>イベントの一意 ID（WorldState 内で発行順に付与）。</summary>
    public long Id;

    /// <summary>発行時の tick。</summary>
    public long Tick;

    /// <summary>イベント種別。</summary>
    public WorldEventType Type;

    /// <summary>主たる主体の EntityId（未使用は -1）。</summary>
    public int ActorId;

    /// <summary>対象 EntityId（未使用は -1）。</summary>
    public int TargetId;

    /// <summary>関連 NodeId（未使用は -1）。</summary>
    public int NodeIdValue;

    /// <summary>追加情報（JSON やログ文字列など）。</summary>
    public string Payload;

    public bool Equals(WorldEvent other) =>
        Id == other.Id && Tick == other.Tick && Type == other.Type
        && ActorId == other.ActorId && TargetId == other.TargetId && NodeIdValue == other.NodeIdValue
        && string.Equals(Payload, other.Payload, StringComparison.Ordinal);

    public override bool Equals(object obj) => obj is WorldEvent other && Equals(other);

    public override int GetHashCode()
    {
        unchecked
        {
            var h = (int)(Id ^ (Id >> 32));
            h = h * 397 ^ (int)(Tick ^ (Tick >> 32));
            h = h * 397 ^ (int)Type;
            h = h * 397 ^ ActorId;
            h = h * 397 ^ TargetId;
            h = h * 397 ^ NodeIdValue;
            h = h * 397 ^ (Payload != null ? Payload.GetHashCode() : 0);
            return h;
        }
    }

    /// <summary>UI・ログ用の短い文字列表現。</summary>
    public override string ToString()
    {
        var a = ActorId >= 0 ? $"actor={ActorId}" : "";
        var t = TargetId >= 0 ? $"target={TargetId}" : "";
        var n = NodeIdValue >= 0 ? $"node={NodeIdValue}" : "";
        var p = string.IsNullOrEmpty(Payload) ? "" : $" {Payload}";
        var parts = new[] { $"[id={Id} t={Tick} {Type}", a, t, n }.Where(s => !string.IsNullOrEmpty(s));
        return string.Join(" ", parts) + "]" + p;
    }
}

/// <summary>世界イベントの種別。</summary>
public enum WorldEventType
{
    Arrived,
    IntentChanged,
    ActivityChanged,
    /// <summary>口論など割り込みデモ用の事件開始。</summary>
    ArgumentStarted,
}
