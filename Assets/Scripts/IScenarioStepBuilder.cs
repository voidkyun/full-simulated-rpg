using System.Collections.Generic;

/// <summary>
/// シナリオのステップ列を返すビルダー。ScenarioDefinition から参照し、登録可能なシナリオをアセットで表現する（Issue #56 レビュー対応）。
/// demo/ 配下のコード直書き登録ではなく、ScenePackage → ScenarioDefinition → 本インターフェース実装アセットで繋ぐ。
/// </summary>
public interface IScenarioStepBuilder
{
    /// <summary>このシナリオのステップ列を返す。</summary>
    List<ScenarioStep> BuildSteps();
}
