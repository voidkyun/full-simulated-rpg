using UnityEngine;

/// <summary>
/// シーン内に配置したコンポーネント経由で ScenePackage を読み込み、GameRunner を初期化する（Issue #56）。
/// Inspector で ScenePackage を1つ参照し、Awake/Start で GameRunner に渡して初期化する。
/// 規約: ScenePackage は Assets/Scenes/&lt;SceneName&gt;/ 直下に配置し、ここで1つだけ指定する（Issue #59）。
/// AfterSceneLoad 属性に依存せず、マルチシーン構成を妨げない設計。
/// </summary>
public class SceneBootstrap : MonoBehaviour
{
    [Tooltip("このシーンで使用する ScenePackage。未設定の場合はエラーログを出して何もしない。規約では Assets/Scenes/<シーン名>/ 直下の ScenePackage を指定する。")]
    [SerializeField] ScenePackage _scenePackage;

    void Awake()
    {
        if (!ValidateConvention())
            return;

        if (_scenePackage == null)
        {
            Debug.LogError("SceneBootstrap: ScenePackage が未設定です。Inspector で ScenePackage を指定してください。規約では Assets/Scenes/<シーン名>/ScenePackage.asset を配置してください。");
            return;
        }

        var runner = Object.FindFirstObjectByType<GameRunner>();
        if (runner == null)
        {
            Debug.LogError("SceneBootstrap: シーンに GameRunner が見つかりません。");
            return;
        }

        if (!runner.Initialize(_scenePackage))
            Debug.LogError("SceneBootstrap: GameRunner.Initialize が失敗しました。");
    }

    /// <summary>
    /// 規約違反（複数 SceneBootstrap など）を検知し、違反時はログを出して false を返す。
    /// </summary>
    bool ValidateConvention()
    {
        var bootstraps = Object.FindObjectsByType<SceneBootstrap>(FindObjectsSortMode.None);
        if (bootstraps.Length > 1)
        {
            var withPackage = 0;
            foreach (var b in bootstraps)
                if (b._scenePackage != null) withPackage++;
            if (withPackage > 1)
            {
                Debug.LogError("SceneBootstrap: 規約違反 — シーンに SceneBootstrap が複数あり、2つ以上で ScenePackage が設定されています。1シーンに SceneBootstrap は1つだけ配置し、その1つだけに ScenePackage を設定してください。");
                return false;
            }
        }
        return true;
    }
}
