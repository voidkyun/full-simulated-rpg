using System;
using UnityEngine;

/// <summary>
/// Unity の Time に依存しないゲーム内時間の単一ソース。
/// 実時間（Time.unscaledDeltaTime）とアキュムレータで tick を制御し、fps 揺れによるずれを防ぐ。
/// 現在時刻・累積 tick 数・1 tick あたりの秒数・時間スケールを提供する。
/// </summary>
public class WorldClock : MonoBehaviour
{
    static WorldClock _instance;

    /// <summary>
    /// シングルトンインスタンス。シーンに WorldClock が1つある前提。
    /// </summary>
    public static WorldClock Instance => _instance;

    [Tooltip("未設定時は下記の値を使用。SimSettings を割り当てると Test/Production で上書き。")]
    [SerializeField] SimSettings _simSettings;

    [Tooltip("SimSettings が無いときの開始 tick。0 = 0:00、28800 = 8:00。")]
    [SerializeField] int _initialTicks = 0;
    [Tooltip("SimSettings が無いときの時間倍率。")]
    [SerializeField] double _timeScale = 1.0;

    /// <summary>
    /// 実行時に SimSettings を差し替える（ScenePackage から初期化する場合など）。
    /// 既に Tick が進んでいる場合は TimeScale と InitialTicks のみ反映され、累積 tick はリセットしない。
    /// </summary>
    public void SetSimSettings(SimSettings simSettings)
    {
        _simSettings = simSettings;
        if (simSettings != null)
        {
            _timeScale = simSettings.TimeScale;
            _initialTicks = simSettings.InitialTicks;
        }
    }

    double _currentTime;
    double _accumulator;
    int _totalTicks;

    /// <summary>
    /// ゲーム開始からの経過秒数（ゲーム内時間）。長時間シミュレーション用に double。
    /// </summary>
    public double CurrentTime => _currentTime;

    /// <summary>
    /// ゲーム開始からの累積 tick 数（発火した Tick の回数）。
    /// </summary>
    public int TotalTicks => _totalTicks;

    /// <summary>
    /// 1 tick あたりの秒数。Constances.GameDeltaTimePerTick を返す。
    /// </summary>
    public double SecondsPerTick => Constances.GameDeltaTimePerTick;

    /// <summary>
    /// ゲーム内時間の進み倍率。実時間 × TimeScale がアキュムレータに加算される。デフォルト 1.0。
    /// </summary>
    public double TimeScale
    {
        get => _timeScale;
        set => _timeScale = value;
    }

    /// <summary>
    /// Tick() 発火時に呼ばれるコールバック。WorldState などが登録してシミュレーションを進める。
    /// </summary>
    public event Action OnTick;

    void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;

        if (_simSettings != null)
        {
            _timeScale = _simSettings.TimeScale;
            _initialTicks = _simSettings.InitialTicks;
        }

        if (_initialTicks > 0)
        {
            _totalTicks = _initialTicks;
            _currentTime = _initialTicks * SecondsPerTick;
        }
    }

    void OnDestroy()
    {
        if (_instance == this)
            _instance = null;
    }

    void Update()
    {
        double realDt = Time.unscaledDeltaTime;
        double scaledDt = realDt * _timeScale;

        _accumulator += scaledDt;

        double secondsPerTick = SecondsPerTick;
        while (_accumulator >= secondsPerTick)
        {
            _accumulator -= secondsPerTick;
            Tick();
        }
    }

    /// <summary>
    /// 1 tick 分のゲーム内時間を進める。Update から経過実時間に応じて複数回呼ばれる。
    /// 登録された OnTick コールバックを発火する。
    /// </summary>
    void Tick()
    {
        _currentTime += SecondsPerTick;
        _totalTicks++;
        OnTick?.Invoke();
    }
}
