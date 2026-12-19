using UnityEngine;

/// <summary>
/// 1体分のエンティティ見た目定義（Prefab 等）。
/// EntityDefinition.ArchetypeKey でシムの Entity と紐付き、EntityViewManager が View 生成に利用する（エンティティ側の指定のみ）。
/// シム層は UnityEngine に依存せず、表示層のみがこのデータを参照する。
/// </summary>
[CreateAssetMenu(fileName = "EntityVisualDefinition", menuName = "Sim/EntityVisualDefinition", order = 2)]
public class EntityVisualDefinition : ScriptableObject
{
    [Tooltip("Entity 1体分の View 用 Prefab。")]
    [SerializeField] GameObject _prefab;

    [Header("紐付け")]
    [Tooltip("EntityDefinition.ArchetypeKey と一致するとこの Prefab が使われる。空の場合はデフォルト見た目として使う。")]
    [SerializeField] string _archetypeKey = "";

    [Header("Animator（オプション）")]
    [Tooltip("差し替え用 AnimatorController。未設定の場合は Prefab 側の Animator をそのまま使用。")]
    [SerializeField] RuntimeAnimatorController _animatorController;

    [Tooltip("ActivityType を渡す Animator の Int パラメータ名。未設定の場合は \"ActivityState\"。")]
    [SerializeField] string _activityStateParamName = "ActivityState";

    /// <summary>エンティティ View 用 Prefab。未設定の場合は null。</summary>
    public GameObject Prefab => _prefab;

    /// <summary>EntityDefinition.ArchetypeKey と一致させるときのキー。空の場合はデフォルト見た目として扱う。</summary>
    public string ArchetypeKey => _archetypeKey ?? "";

    /// <summary>差し替え用 AnimatorController。null の場合は Prefab の Animator をそのまま使用。</summary>
    public RuntimeAnimatorController AnimatorController => _animatorController;

    /// <summary>ActivityType を渡す Animator の Int パラメータ名。</summary>
    public string ActivityStateParamName => string.IsNullOrEmpty(_activityStateParamName) ? "ActivityState" : _activityStateParamName;

    /// <summary>指定した archetypeKey にマッチするか（空でなく一致する場合）。</summary>
    public bool MatchesArchetypeKey(string archetypeKey)
    {
        return !string.IsNullOrEmpty(_archetypeKey) && _archetypeKey == archetypeKey;
    }
}
