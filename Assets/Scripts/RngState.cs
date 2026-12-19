using System;

/// <summary>
/// 再現可能な乱数用の状態。保存・復元で同じ乱数列を再現する。
/// </summary>
[Serializable]
public struct RngState
{
    public int Seed;
    /// <summary>呼び出し回数（復元時に同じ回数だけ進める用）。</summary>
    public int CallCount;

    public RngState(int seed, int callCount = 0)
    {
        Seed = seed;
        CallCount = callCount;
    }

    /// <summary>
    /// [0, maxExclusive) の一様な整数を返し、次の状態を out で返す。再現用に CallCount を 1 進める。
    /// </summary>
    public static int NextInt(RngState current, int maxExclusive, out RngState next)
    {
        if (maxExclusive <= 0) { next = new RngState(current.Seed, current.CallCount + 1); return 0; }
        var r = new Random(current.Seed);
        for (int i = 0; i < current.CallCount; i++)
            r.Next();
        int v = r.Next(maxExclusive);
        next = new RngState(current.Seed, current.CallCount + 1);
        return v;
    }

    /// <summary>
    /// ストリーム用の決定的 [0, 1) を返す。CallCount を進めず、seed と streamKey・scenarioKey・stepIndex から副シードを組み立てて乱数を得る。
    /// 条件評価など「副作用なしで同 seed なら同じ結果」が必要なときに使用する（シナリオ専用 streamKey 推奨）。
    /// </summary>
    public static double NextDoubleFromStream(int seed, string streamKey, string scenarioKey, int stepIndex)
    {
        int streamHash = (streamKey ?? "").GetHashCode();
        int scenarioHash = (scenarioKey ?? "").GetHashCode();
        unchecked
        {
            int subSeed = seed ^ streamHash ^ (scenarioHash * 31) ^ (stepIndex * 31 * 31);
            return new Random(subSeed).NextDouble();
        }
    }
}
