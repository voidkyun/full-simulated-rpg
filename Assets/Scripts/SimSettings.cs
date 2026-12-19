using UnityEngine;

/// <summary>
/// シミュレーション時間のテスト用・本番用設定。WorldClock が参照する。
/// </summary>
[CreateAssetMenu(fileName = "SimSettings", menuName = "SimSettings", order = 0)]
public class SimSettings : ScriptableObject
{
    public enum Mode
    {
        Production,
        Test,
    }

    [SerializeField] Mode _mode = Mode.Test;

    [Header("本番")]
    [Tooltip("ゲーム内時間の進み倍率。1 = 実時間に近い（1 tick = 1/60 実秒）。")]
    [SerializeField] double _productionTimeScale = 1.0;
    [Tooltip("開始 tick。0 = 0:00 スタート。")]
    [SerializeField] int _productionInitialTicks = 0;

    [Header("テスト（約1実分で1ゲーム日）")]
    [Tooltip("24 で約1実分で1ゲーム日。")]
    [SerializeField] double _testTimeScale = 24.0;
    [Tooltip("28800 = 8:00 スタート（すぐ動く）。")]
    [SerializeField] int _testInitialTicks = 28800;

    public Mode CurrentMode => _mode;

    public double TimeScale => _mode == Mode.Test ? _testTimeScale : _productionTimeScale;
    public int InitialTicks => _mode == Mode.Test ? _testInitialTicks : _productionInitialTicks;
}
