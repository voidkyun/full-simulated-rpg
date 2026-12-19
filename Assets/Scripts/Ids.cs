using System;

/// <summary>
/// エンティティを一意に識別する ID。int のラッパー。
/// </summary>
[Serializable]
public struct EntityId : IEquatable<EntityId>
{
    public readonly int Value;

    public EntityId(int value)
    {
        Value = value;
    }

    public static implicit operator int(EntityId id) => id.Value;
    public static implicit operator EntityId(int value) => new EntityId(value);

    public bool Equals(EntityId other) => Value == other.Value;
    public override bool Equals(object obj) => obj is EntityId other && Equals(other);
    public override int GetHashCode() => Value.GetHashCode();
    public override string ToString() => Value.ToString();
    public static bool operator ==(EntityId a, EntityId b) => a.Value == b.Value;
    public static bool operator !=(EntityId a, EntityId b) => a.Value != b.Value;

    /// <summary>無効な ID の表現。</summary>
    public static EntityId None => new EntityId(-1);
}

/// <summary>
/// ノード（ウェイポイント）を一意に識別する ID。int のラッパー。
/// Map.NodeDef.Id や経路探索と互換にするため int との相互変換を提供する。
/// </summary>
[Serializable]
public struct NodeId : IEquatable<NodeId>
{
    public readonly int Value;

    public NodeId(int value)
    {
        Value = value;
    }

    public static implicit operator int(NodeId id) => id.Value;
    public static implicit operator NodeId(int value) => new NodeId(value);

    public bool Equals(NodeId other) => Value == other.Value;
    public override bool Equals(object obj) => obj is NodeId other && Equals(other);
    public override int GetHashCode() => Value.GetHashCode();
    public override string ToString() => Value.ToString();
    public static bool operator ==(NodeId a, NodeId b) => a.Value == b.Value;
    public static bool operator !=(NodeId a, NodeId b) => a.Value != b.Value;

    /// <summary>無効なノードの表現。</summary>
    public static NodeId None => new NodeId(-1);
}
