using UnityEngine;

/// <summary>
/// エンティティ定義の集合。1シーンで使用する EntityDefinition 群を保持する。
/// ScenePackage から参照される。
/// </summary>
[CreateAssetMenu(fileName = "EntitySetDefinition", menuName = "Sim/EntitySetDefinition", order = 1)]
public class EntitySetDefinition : ScriptableObject
{
    [SerializeField] EntityDefinition[] _definitions = System.Array.Empty<EntityDefinition>();

    /// <summary>エンティティ定義の配列。EntityId のインデックスと対応させる想定。</summary>
    public EntityDefinition[] Definitions => _definitions ?? System.Array.Empty<EntityDefinition>();
}
