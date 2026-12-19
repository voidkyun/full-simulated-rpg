using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Issue #62: ScenePackage 経由の起動フローが壊れていないことを自動検証するテスト。
/// ScenePackage から GameRunner を初期化し、headless で N tick 進めて EventLog のハッシュを確認する。
/// demo/ 配下のコード（DemoWorldStateFactory など）には依存しない。
/// </summary>
public static class ScenePackageReproducibilityTest
{
    const string PackagePath = "Assets/Scenes/sample_scene/ScenePackage.asset";
    const string BaselineFileName = "ScenePackageReproBaseline.txt";
    const string ActualLogSuffix = "_ScenePackageReproActual.txt";

    /// <summary>テストケース: (seed, ticks)。ScenePackage 経由の起動で決定論を確認する。</summary>
    static readonly (int seed, int ticks)[] Cases = new[]
    {
        (12345, 30000),
    };

    /// <summary>
    /// Issue #62 Acceptance: ScenePackage 経由で WorldState を初期化して N tick 進めたとき、
    /// 同一 seed / tick で EventLog のハッシュが一致し、ベースラインがあればそれとも一致する。
    /// </summary>
    [MenuItem("Tests/ScenePackage Reproducibility (Issue 62)")]
    public static void Run()
    {
        var package = AssetDatabase.LoadAssetAtPath<ScenePackage>(PackagePath);
        if (package == null)
        {
            Debug.LogError($"[ScenePackage Repro] ScenePackage が見つかりませんでした: {PackagePath}。DemoScenePackageSetup などで sample_scene の ScenePackage を生成してください。");
            return;
        }
        if (!package.Validate())
        {
            Debug.LogError("[ScenePackage Repro] ScenePackage.Validate が失敗しました。必須参照を確認してください。");
            return;
        }

        var baseline = ReadBaseline();

        foreach (var (seed, ticks) in Cases)
        {
            // 同 seed で 2 回実行して一致することを確認（決定論）
            var (hash1, _) = RunHeadlessWithScenePackage(package, seed, ticks);
            var (hash2, _) = RunHeadlessWithScenePackage(package, seed, ticks);
            if (string.IsNullOrEmpty(hash1) || string.IsNullOrEmpty(hash2))
            {
                // 既に詳細なログを出しているはずなのでここでは return のみ。
                return;
            }
            if (hash1 != hash2)
            {
                Debug.LogError($"[ScenePackage Repro] 同 seed={seed} ticks={ticks} で 2 回実行したハッシュが一致しません: {hash1} vs {hash2}");
                return;
            }

            if (baseline != null && baseline.TryGetValue((seed, ticks), out var expectedHash))
            {
                if (hash1 != expectedHash)
                {
                    var (_, canonical) = RunHeadlessWithScenePackage(package, seed, ticks);
                    var actualPath = GetActualLogPath(seed, ticks);
                    File.WriteAllText(actualPath, canonical ?? string.Empty, Encoding.UTF8);
                    Debug.LogError($"[ScenePackage Repro] seed={seed} ticks={ticks} のハッシュがベースラインと不一致です。期待={expectedHash} 実際={hash1}。実際のログは {actualPath} に出力しました。ベースライン更新が必要な場合は Tests > ScenePackage Reproducibility Update Baseline (Issue 62) を実行してください。");
                    return;
                }
            }
        }

        if (baseline == null || baseline.Count == 0)
            Debug.Log("[ScenePackage Repro] ベースラインファイルがありません。Tests > ScenePackage Reproducibility Update Baseline (Issue 62) で作成してください。同 seed 2 回一致は確認済みです。");
        else
            Debug.Log("[ScenePackage Repro] OK: ScenePackage 経由の起動で、同 seed / tick で EventLog ハッシュが一致し、ベースラインとも一致しました。");
    }

    /// <summary>
    /// ScenePackage を適用して GameRunner を headless で初期化し、N tick 進めて EventLog のハッシュと正規文字列を返す。
    /// </summary>
    static (string hash, string canonical) RunHeadlessWithScenePackage(ScenePackage package, int seed, int ticks)
    {
        if (package == null)
        {
            Debug.LogError("[ScenePackage Repro] RunHeadlessWithScenePackage: package が null です。");
            return (null, null);
        }

        // MapDefinition を適用して、WorldState.Tick 内の経路探索・辺重み参照が ScenePackage ベースのグラフを使うようにする。
        package.MapDefinition?.ApplyToMap();

        var go = new GameObject("ScenePackageReproRunner");
        try
        {
            var runner = go.AddComponent<GameRunner>();

            // GameRunner.Initialize は ScenePackage.Validate / InitializeFromScenePackage / CreateWorldStateFromPackage / Scenario 登録までを一括で行う。
            // WorldClock や EntityViewManager が無くても headless では問題ない。
            // seed は GameRunner.RngSeed を経由して WorldState.RngState に渡る。
            typeof(GameRunner).GetField("_rngSeed", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                ?.SetValue(runner, seed);

            if (!runner.Initialize(package))
            {
                Debug.LogError("[ScenePackage Repro] GameRunner.Initialize が失敗しました。ScenePackage の設定や関連アセットを確認してください。");
                return (null, null);
            }

            var world = runner.WorldState;
            if (world == null)
            {
                Debug.LogError("[ScenePackage Repro] GameRunner.Initialize 後に WorldState が null です。");
                return (null, null);
            }

            for (int t = 0; t < ticks; t++)
                world.Tick();

            var canonical = EventLogToCanonicalString(world.EventLog);
            var hash = ComputeSha256Hex(canonical);
            return (hash, canonical);
        }
        finally
        {
            Object.DestroyImmediate(go);
        }
    }

    static string GetBaselinePath()
    {
        return Path.Combine(Application.dataPath, "Scripts", "Editor", BaselineFileName);
    }

    static string GetActualLogPath(int seed, int ticks)
    {
        return Path.Combine(Application.dataPath, "..", $"scenePkg_seed{seed}_ticks{ticks}{ActualLogSuffix}");
    }

    /// <summary>ベースラインファイルを読んで (seed, ticks) → hash の辞書にする。無い場合は null。</summary>
    static Dictionary<(int seed, int ticks), string> ReadBaseline()
    {
        var path = GetBaselinePath();
        if (!File.Exists(path))
            return null;
        var dict = new Dictionary<(int seed, int ticks), string>();
        foreach (var line in File.ReadAllLines(path, Encoding.UTF8))
        {
            var t = line.Trim();
            if (string.IsNullOrEmpty(t) || t.StartsWith("#"))
                continue;
            var parts = t.Split(',');
            if (parts.Length < 3)
                continue;
            if (int.TryParse(parts[0].Trim(), out int seed) && int.TryParse(parts[1].Trim(), out int ticks))
                dict[(seed, ticks)] = parts[2].Trim();
        }
        return dict;
    }

    /// <summary>EventLog を 1 行 1 イベントの正規文字列にし、ハッシュ計算用にする。</summary>
    static string EventLogToCanonicalString(List<WorldEvent> log)
    {
        if (log == null || log.Count == 0)
            return "";
        var sb = new StringBuilder();
        foreach (var ev in log)
        {
            sb.Append(ev.Id).Append(',')
              .Append(ev.Tick).Append(',')
              .Append((int)ev.Type).Append(',')
              .Append(ev.ActorId).Append(',')
              .Append(ev.TargetId).Append(',')
              .Append(ev.NodeIdValue).Append(',')
              .Append(ev.Payload ?? "").AppendLine();
        }
        return sb.ToString();
    }

    /// <summary>UTF-8 バイト列の SHA256 を 16 進文字列で返す。</summary>
    static string ComputeSha256Hex(string content)
    {
        if (content == null)
            content = "";
        var bytes = Encoding.UTF8.GetBytes(content);
        using (var sha = SHA256.Create())
        {
            var hash = sha.ComputeHash(bytes);
            var sb = new StringBuilder(hash.Length * 2);
            foreach (var b in hash)
                sb.Append(b.ToString("x2"));
            return sb.ToString();
        }
    }

    /// <summary>現在の ScenePackage ベース実装でベースラインファイルを生成・上書きする。</summary>
    [MenuItem("Tests/ScenePackage Reproducibility Update Baseline (Issue 62)")]
    public static void UpdateBaseline()
    {
        var package = AssetDatabase.LoadAssetAtPath<ScenePackage>(PackagePath);
        if (package == null)
        {
            Debug.LogError($"[ScenePackage Repro] ScenePackage が見つかりませんでした: {PackagePath}。DemoScenePackageSetup などで sample_scene の ScenePackage を生成してください。");
            return;
        }
        if (!package.Validate())
        {
            Debug.LogError("[ScenePackage Repro] ScenePackage.Validate が失敗しました。必須参照を確認してください。");
            return;
        }

        var path = GetBaselinePath();
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            Directory.CreateDirectory(dir);

        var lines = new List<string>
        {
            "# seed,ticks,hash (Issue #62 ScenePackage 再現性テスト用。手で編集しないでください。Update Baseline で更新)",
            ""
        };

        foreach (var (seed, ticks) in Cases)
        {
            var (hash, _) = RunHeadlessWithScenePackage(package, seed, ticks);
            if (string.IsNullOrEmpty(hash))
            {
                Debug.LogError("[ScenePackage Repro] ベースライン更新中にハッシュ計算に失敗しました。詳細ログを確認してください。");
                return;
            }
            lines.Add($"{seed},{ticks},{hash}");
        }

        File.WriteAllLines(path, lines, Encoding.UTF8);
        Debug.Log($"[ScenePackage Repro] ベースラインを更新しました: {path}");
    }
}

