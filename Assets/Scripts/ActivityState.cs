using System;

/// <summary>
/// 「いま何してるか」を表す状態。イベント反応・噂拡散の土台。
/// type, startedAtTick, relatedNode/entity, untilTick を持つ。
/// </summary>
[Serializable]
public class ActivityStateData
{
    /// <summary>アクティビティの種類。</summary>
    public ActivityType Type;

    /// <summary>このアクティビティを開始した tick。</summary>
    public long StartedAtTick;

    /// <summary>関連ノード ID（未使用時は -1）。</summary>
    public int RelatedNodeId;

    /// <summary>関連エンティティ ID（未使用時は -1）。</summary>
    public int RelatedEntityId;

    /// <summary>このアクティビティが終了予定の tick（未定は -1）。</summary>
    public long UntilTick;

    /// <summary>JSON デシリアライズ・Reflection 用。引数なしでインスタンス化するためのコンストラクタ。</summary>
    public ActivityStateData() { }

    public ActivityStateData(
        ActivityType type,
        long startedAtTick,
        int relatedNodeId = -1,
        int relatedEntityId = -1,
        long untilTick = -1)
    {
        Type = type;
        StartedAtTick = startedAtTick;
        RelatedNodeId = relatedNodeId;
        RelatedEntityId = relatedEntityId;
        UntilTick = untilTick;
    }

    /// <summary>状態ログ用の短い文字列。</summary>
    public string ToLogString()
    {
        var node = RelatedNodeId >= 0 ? $",node={RelatedNodeId}" : "";
        var entity = RelatedEntityId >= 0 ? $",entity={RelatedEntityId}" : "";
        var until = UntilTick >= 0 ? $",until={UntilTick}" : "";
        return $"{Type}(since={StartedAtTick}{node}{entity}{until})";
    }
}
