using System;

/// <summary>
/// 離散移動の状態。1辺（fromNode→toNode）を totalTicks で渡り、tick ごとに remainingTicks を減らし 0 で到達する。
/// </summary>
[Serializable]
public class MoveState
{
    /// <summary>出発ノード。</summary>
    public NodeId FromNode;

    /// <summary>目標ノード。</summary>
    public NodeId ToNode;

    /// <summary>到着までの残り tick 数。0 で到達。</summary>
    public int RemainingTicks;

    /// <summary>この辺を渡るのに要する総 tick 数。</summary>
    public int TotalTicks;

    public MoveState() { }

    public MoveState(NodeId fromNode, NodeId toNode, int remainingTicks, int totalTicks)
    {
        FromNode = fromNode;
        ToNode = toNode;
        RemainingTicks = remainingTicks;
        TotalTicks = totalTicks;
    }
}
