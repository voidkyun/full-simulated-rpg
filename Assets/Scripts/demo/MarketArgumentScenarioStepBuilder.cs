using System.Collections.Generic;
using UnityEngine;

namespace Demo
{
/// <summary>
/// 市場口論シナリオのステップ列を返すビルダーアセット。ScenarioDefinition の StepBuilder として参照する（Issue #56 レビュー対応）。
/// </summary>
[CreateAssetMenu(fileName = "MarketArgumentScenarioStepBuilder", menuName = "Sim/Demo/MarketArgumentScenarioStepBuilder", order = 0)]
public class MarketArgumentScenarioStepBuilder : ScriptableObject, IScenarioStepBuilder
{
    public List<ScenarioStep> BuildSteps() => MarketArgumentScenario.BuildSteps();
}
}
