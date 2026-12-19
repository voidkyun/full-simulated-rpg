# Full Simulated RPG Demo

Unity で作成した RPG デモプロジェクトです。

## 環境

- **Unity**: 6000.3.9f1 (Unity 6)
- **レンダーパイプライン**: Universal Render Pipeline (URP)
- **入力**: Input System (新入力システム)

## 主なパッケージ

- Universal Render Pipeline
- Input System
- AI Navigation
- Timeline
- Visual Scripting

## セットアップ

1. [Unity Hub](https://unity.com/download) で Unity 6 をインストール
2. このリポジトリをクローン
3. Unity Hub の「プロジェクトを追加」でクローンしたフォルダを指定
4. プロジェクトを開く（初回はスクリプトのコンパイルなどで時間がかかることがあります）

## プロジェクト構成

```
Assets/
├── Scenes/        # シーン
├── Scripts/       # C# スクリプト
└── Settings/      # URP 等の設定
```

## シーンとデータの配置ルール（Issue #59）

「シーンと同じ名前のフォルダに必要な定義を置けば再生できる」規約に従ってください。

- **フォルダ規約**: シーン `<SceneName>.unity` に対応するデータは、同じ名前のフォルダにまとめます。

```
Assets/Scenes/<SceneName>/
    ScenePackage.asset   # 必須。このシーンで使う ScenePackage（直下に1つのみ）
    Map/                 # マップ関連アセット（任意）
    Entities/            # エンティティ定義など（任意）
    Scenarios/           # シナリオ定義（任意）
    Visuals/             # 見た目定義など（任意）
```

- **ScenePackage**: `<SceneName>` フォルダの直下に `ScenePackage.asset` を1つ配置し、SceneBootstrap の Inspector でそのアセットを指定します。
- **新規シーン追加時**: メニュー **Simulation > Create Scene Package Structure** で、現在開いているシーン名のフォルダとサブフォルダ・初期 ScenePackage を自動作成できます。
- **規約違反時**: シーンに SceneBootstrap が複数ある、または ScenePackage が未設定・規約パス外の場合、実行時にログでエラーが出力されます。

## 新規シーン作成手順とデータ定義ガイドライン（Issue #61）

このプロジェクトは「ScenePackage 1つで 1 シーン分のデータを束ねる」設計になっています。  
以下の手順に従うことで、README だけを見て新しいシーンを構築できます。

### 1. 新規シーンの作成

1. `Assets/Scenes` フォルダを選択し、**Create > Scene** から新しいシーンを作成します。
2. シーン名を決めます（例: `my_scene`）。  
   以降、このシーンに対応するフォルダは `Assets/Scenes/my_scene/` となります。

### 2. シーンと同名フォルダの作成

1. Project ウィンドウで `Assets/Scenes/` を右クリックし、**Create > Folder** でシーンと同名のフォルダ（例: `my_scene`）を作成します。
2. 必要に応じて、フォルダ内にサブフォルダを作成します。

```
Assets/Scenes/my_scene/
    ScenePackage.asset   # 必須。このシーンで使う ScenePackage（直下に1つのみ）
    Map/                 # マップ関連アセット（任意）
    Entities/            # エンティティ定義など（任意）
    Scenarios/           # シナリオ定義（任意）
    Visuals/             # 見た目定義など（任意）
```

### 3. ScenePackage の作成と設定

1. `Assets/Scenes/my_scene/` フォルダを選択し、右クリックから **Create > Sim > ScenePackage** を作成します。
2. アセット名はそのまま `ScenePackage` で構いません（規約上はフォルダ直下に 1 つあればよい）。
3. `ScenePackage` を選択し、Inspector で以下の参照を設定します。

- **MapDefinition**  
  - このシーンのマップグラフ（ノード・辺・噂伝播対象ノード）を定義するアセットです。  
  - `Create > Sim > MapDefinition` から作成し、ノードと辺を登録します。  
  - `ApplyToMap()` によりシーン起動時の Map のデフォルト状態が決まります。
- **EntitySetDefinition**  
  - シーンに登場するエンティティ（住民・商人・衛兵など）の一覧を保持するアセットです。  
  - 各エンティティは `EntityDefinition` を通して、名前・陣営 (`FactionRole`)・自宅/仕事場ノード・スケジュール参照 (`ScheduleRef`) を持ちます。
- **EntityVisualDefinitions**  
  - エンティティ 1 体分の見た目 (`Prefab`) と `ArchetypeKey` をまとめた `EntityVisualDefinition` の配列です。  
  - `EntityDefinition.ArchetypeKey` と一致する `ArchetypeKey` を持つ定義があれば、その Prefab が使用されます。  
  - `ArchetypeKey` が空の定義は「デフォルト見た目」として扱われ、一致するキーが無い場合に使用されます。
- **ScenarioDefinitions**  
  - このシーンで再生するシナリオ（イベント列）を表す `ScenarioDefinition` の配列です。  
  - `ScenarioKey` が `WorldState.Scenarios` や `GameRunner.RegisterScenario` に渡すキーと一致している必要があります。  
  - ステップ列は `IScenarioStepBuilder` 実装、または `ScenarioStepDefinition` のリストから構成します。
- **SimSettings**  
  - ゲーム内時間の進み方・開始時刻を切り替える設定アセットです。  
  - `Mode`（Production/Test）ごとに `TimeScale` と `InitialTicks` を持ち、`WorldClock` がこれを参照して時間を進めます。
- **ScheduleSetDefinition（任意）**  
  - 必要に応じて、`WorldState.Schedules` に登録するスケジュール群をまとめたアセットを指定します。  
  - `ScheduleRef` で参照されるスケジュール名と `ScheduleSetDefinition` 内の `Name` を一致させてください。

ScenePackage は「参照を束ねるだけ」のシンプルなコンテナであり、Addressables など別のロード機構へ移行しやすいように設計されています。

### 4. SceneBootstrap の配置

1. `Assets/Scenes/my_scene.unity` を開きます。
2. 空の GameObject を作成し、名前を `SceneBootstrap` などにして `SceneBootstrap` コンポーネントをアタッチします。
3. `SceneBootstrap` の Inspector で、`ScenePackage` フィールドに `Assets/Scenes/my_scene/ScenePackage.asset` を割り当てます。  
   - 1 シーン内に `SceneBootstrap` は 1 つだけ配置し、その 1 つだけに ScenePackage を設定してください。
4. シーン内に `GameRunner`（WorldState やシナリオの入口）と `EntityViewManager`（見た目管理）が 1 つずつ存在することを確認します。  
   demo を参考に、WorldClock や NodePositions、NavMesh のベイクも済ませておきます。

### 5. 再生して確認する

1. シーンを保存し、再生ボタンを押します。
2. コンソールに以下のようなエラーが出ていないか確認します。
   - `SceneBootstrap: ScenePackage が未設定です。...`
   - `GameRunner.Initialize: ScenePackage が未設定です。`
   - `ScenePackage '<name>': XXX が未設定です。`
3. エラーが無い状態で、エンティティが NavMesh 上を移動し、シナリオが期待通りに進行していればセットアップ完了です。

---

### 定義アセットの役割と責務まとめ

- **MapDefinition**
  - マップのノード (`NodeId`) と辺（接続関係）、噂伝播の対象ノード ID を定義します。
  - `ApplyToMap()` により、シミュレーション開始前に Map のグラフがセットアップされます。
- **EntityDefinition / EntitySetDefinition**
  - 各エンティティの「論理的な情報」（名前・陣営・自宅/仕事場/余暇ノード・スケジュール参照など）を定義します。
  - `ScheduleRef` は `WorldState.Schedules` に登録されたスケジュール名と一致させる必要があります。
- **EntityVisualDefinition**
  - 各エンティティの見た目 (Prefab) とアニメーション設定を定義します。
  - `ArchetypeKey` を使って `EntityDefinition` と紐付け、`EntityViewManager` が適切な Prefab を選択します。
- **ScenarioDefinition**
  - シナリオの識別子（`ScenarioKey`）とステップ列（`ScenarioStep` のリスト）を保持します。
  - `ScenarioKey` は `GameRunner` から登録され、`WorldState.Scenarios` にも同じキーで登録されます。
- **SimSettings**
  - 本番用 / テスト用の時間スケールと開始 tick を管理し、`WorldClock` がこれを参照して時間を進めます。

---

### よくあるエラーとチェックポイント

- **ScenePackage 未設定**
  - 症状: 再生時に `SceneBootstrap: ScenePackage が未設定です。...` や `GameRunner.Initialize: ScenePackage が未設定です。` が表示される。
  - 対処: シーン内の `SceneBootstrap` コンポーネントの `ScenePackage` フィールドに、`Assets/Scenes/<SceneName>/ScenePackage.asset` を割り当ててください。

- **ID 不一致（スケジュール / ノードなど）**
  - 症状: コンソールに  
    `GameRunner: エンティティ [i] の ScheduleRef 'xxx' が WorldState.Schedules に存在しません。ScheduleSetDefinition に該当スケジュールを登録してください。`  
    が表示される、またはエンティティが動かない。
  - 対処: `ScheduleSetDefinition` 内の `Name` と、各 `EntityDefinition.ScheduleRef` が一致しているか確認してください。  
    また、MapDefinition のノード ID と NodePositions / Constances の定義が揃っているかも合わせて確認します。

- **Prefab 未設定 / 見た目が意図通りにならない**
  - 症状: エンティティがすべてシリンダーで表示される、または想定した 3D モデルにならない。
  - 対処: `EntityVisualDefinition` の `Prefab` が設定されているか、`ArchetypeKey` が `EntityDefinition.ArchetypeKey` と一致しているかを確認してください。  
    デフォルト見た目を用意したい場合は、`ArchetypeKey` を空にした `EntityVisualDefinition` を 1 つ登録しておきます。

上記を満たせば、README だけを参照しても新規シーンを構築し、シミュレーションを再生できる状態になります。

## デモ（sample_scene）の再生

### 1. Simulation メニューからの自動セットアップ

このプロジェクトには、Simulation メニューから呼び出せる 2 種類のセットアップ用メニューがあります。

- **Simulation > Setup Sample Scene Package**  
  - デモ用の `sample_scene` と、そのシーンで使う ScenePackage・各種定義アセットをまとめて生成・更新します。  
  - `Assets/Scenes/sample_scene.unity` が無い場合は、以下のルートオブジェクトを含むシーンを自動生成します。  
    - Ground / NodePositions / WorldClock / EntityViewManager / GameRunner / SceneBootstrap / SimLogView / ScenarioDebugView
  - SceneBootstrap には自動で ScenePackage が割り当てられ、すぐに再生して挙動を確認できます。

- **Simulation > Create Scene Package Structure**  
  - 現在アクティブなシーン名に対応するフォルダと、空の ScenePackage.asset・サブフォルダ（Map, Entities, Scenarios, Visuals）を規約どおりに作成します。  
  - 既に同名の ScenePackage.asset が存在する場合は、既存アセットを選択してハイライトするだけで、上書きは行いません。

### 2. 手順

1. デモを試したい場合は **Simulation > Setup Sample Scene Package** を実行する。  
   - ScenePackage・関連アセットに加え、`sample_scene.unity` が無い場合はシーンも自動作成されます。
2. `Assets/Scenes/sample_scene.unity` を開き、再生する。

（既に sample_scene がある場合は ScenePackage の割り当てと NavMesh・SceneBootstrap まわりの更新のみ行われます。フレームワーク本体は demo フォルダに依存しない設計です。）
