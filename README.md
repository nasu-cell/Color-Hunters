# Color Hunters

ステージのタイルを自分の色で塗り広げ、制限時間内により多くの面積を獲得した方が勝つ **1 対 1 のオンライン対戦陣取りアクション** です。
パンチ・チャージショット・地雷・アイテムで相手を妨害しながら、陣地を奪い合います。
  <img src="Images/colorhunters-title.png" alt="ColorHuntersのプレイ画面" width="700">

## 目次

- [概要](#概要)
- [開発情報](#開発情報)
- [プレイ方法](#プレイ方法)
- [使用技術](#使用技術)
- [実装内容](#実装内容)
- [こだわり・工夫](#こだわり工夫)
- [ディレクトリ構成](#ディレクトリ構成)
- [スクリーンショット](#スクリーンショット)
- [使用アセット](#使用アセット)

---

## 概要

### どんなゲームか

| 項目 | 詳細 |
|------|------|
| ジャンル | 3D オンライン対戦 陣取りアクション(2 人対戦・赤 vs 青) |
| プラットフォーム | Windows(PC) |

1. タイトル画面から「マッチング」へ進む
2. 4 桁のルーム番号を入力(またはランダム生成して相手に伝える)し、同じ番号を入れた相手と同じ部屋に入る
3. 2 人とも **Ready** を押すとゲームシーンへ移り、3 秒のカウントダウン後に試合開始
4. キャラクターが歩いたタイルが自分の色に塗られる。90 秒の試合中、攻撃やアイテムで相手を妨害しながら塗り広げる
5. HP が 0 になる・ステージから落下すると、リスポーン地点に戻され数秒間動けなくなる
6. 時間切れの時点で塗ったタイル数が多い方の勝利。結果画面から 2 人そろって待機画面に戻り、再戦できる

### 制作の目的

> 自分で作ったオフラインの対戦ゲームを、**AI に頼りながらオンライン対応させ、その過程でオンライン同期の仕組みを学ぶこと** を目的としています。
> オンライン化のコードは AI(Claude)がほぼ書いています。自分は動作を確認しながら、「なぜこの値は `[Networked]` なのか」「なぜここは RPC なのか」といった同期の考え方を理解することに力を入れています。

---

## 開発情報

| 項目 | 詳細 |
|------|------|
| 開発期間 | 2026 年 10 月 〜 制作中 |
| 開発人数 | 1 人(+ AI によるコーディング支援) |
| 担当(自分で実装) | 企画、オフライン版のゲームプレイ全般(キャラクターの移動・ダッシュ・ジャンプ・近接攻撃・チャージショット・地雷・ノックバック、タイルを塗る仕組み、アイテム効果、エリア占領、見下ろしカメラ、アニメーション設定)、アセットの選定・導入、ステージ制作 |
| AI が主に実装 | Photon Fusion 2 によるオンライン化(既存スクリプトの同期対応、マッチング・ルーム番号、試合進行、アイテム出現、リスポーン)、UI・メニュー、BGM・SE の再生処理 |

> コミット履歴では、2026/11/13 の「エリア処理実装」までが自分で書いたオフライン版で、2026/11/18 の「移動と近接攻撃の同期」以降が AI を使ったオンライン化です。

---

## プレイ方法

### ブラウザでプレイ

unityroomでデモ版を公開しています：[こちらからプレイ](https://unityroom.com/games/colorhunters-demo)

### プレイ動画

> [![デモ動画](https://img.youtube.com/vi/2F9Oz7VM_CY/0.jpg)](https://www.youtube.com/watch?v=2F9Oz7VM_CY)

### 動作環境

- Unity **6000.4.10f1**(Unity 6)以降
- インターネット接続(Photon Cloud を利用)
- Photon Fusion の **App ID**(下記手順で設定)
- キーボード&マウス、またはゲームパッド

### Unity エディタで起動する手順

```bash
# 1. リポジトリのクローン
git clone https://github.com/nasu-cell/Color-Hunters.git

# 2. Unity Hub でプロジェクトを開く
#    [Open] → クローンしたフォルダを選択

# 3. Photon の App ID を設定する
#    PhotonAppSettings.asset は .gitignore で除外しているため、各自で作成する
#    メニュー [Tools] → [Fusion] → [Fusion Hub] から Fusion 用の App ID を入力

# 4. 最初のシーンを開く
#    Assets/Scenes/TitleScene.unity

# 5. Play ボタンでゲーム開始
#    1 台の PC で 2 人分を確認する場合は、Multiplayer Play Mode または
#    ParrelSync でクローンしたエディタをもう 1 つ起動する
```

> **1 台の PC で 2 人テストするとき**
> 入力デバイスを「キーボード側」「ゲームパッド側」に分けられます。
> - Multiplayer Play Mode:Player Tag に `Keyboard` / `Gamepad` を設定
> - ParrelSync:クローン側の Arguments に `keyboard` / `gamepad` / `all` を記入(空ならゲームパッドのみ)
> - ビルド版:起動引数 `-inputDevice keyboard` / `gamepad` / `all`

### 操作方法

| 操作 | キーボード&マウス | ゲームパッド |
|------|------------------|--------------|
| 移動 | `W` `A` `S` `D` | 左スティック |
| ダッシュ(スタミナ消費) | `Left Shift` | `LT` |
| ジャンプ | `Space` | `B`(東ボタン) |
| パンチ(近接攻撃) | `左クリック` | `RT` |
| チャージショット(長押しで溜め、離して発射) | `右クリック` | `RB` |
| 地雷設置 | `Q` | `LB` |
| 衝撃波アイテム使用 | `E` | `X`(西ボタン) |
| メニュー | `Esc` | `Start` |
| UI 決定 / 戻る | `Enter` / `Backspace` | `B` / `A` |

---

## 使用技術

| カテゴリ | 技術 |
|----------|------|
| **ゲームエンジン** | Unity 6000.4.10f1 |
| **言語** | C# |
| **ネットワーク** | Photon Fusion 2(Shared モード) |
| **非同期処理** | UniTask |
| **グラフィクス** | URP(Universal Render Pipeline) |
| **UI** | uGUI / TextMesh Pro |
| **入力** | Input System |
| **サウンド** | AudioMixer(BGM / SE グループ別の音量調整) |
| **マルチプレイ検証** | Multiplayer Play Mode / ParrelSync |
| **AI 支援** | Claude(オンライン化のコーディング) |
| **バージョン管理** | Git / GitHub(機能ごとに feature ブランチ → Pull Request) |
| **開発環境** | Windows 11 / Visual Studio |

---

## 実装内容

実装内容は **自分で実装したゲームプレイ部分** と **AI が実装したオンライン化部分** に分けて記載しています。

### 全体構成

```
★ = 自分で実装(オンライン化の際に AI が同期処理を追加)
☆ = AI が実装

[プレイヤー Prefab]
★ PlayerController       移動・ダッシュ・ジャンプ・攻撃・ノックバックの状態管理
  ├─ ★ PlayerInputHandler    Input System からの入力
  ├─ ★ PlayerStatus          HP・スタミナ・能力値
  ├─ ★ PlayerInventory       アイテム効果の残り時間と衝撃波の所持数
  ├─ ★ TilePaintSystem       足元のタイルを塗る
  ├─ ★ PlayerMineController  設置中の地雷の上限管理
  ├─ ★ PlayerAnimationController
  ├─ ☆ PlayerNetworkSetup    自分のキャラ / 相手のキャラで入力・制御を ON/OFF
  └─ ☆ PlayerSound           SE を両方の画面で鳴らす

[ステージ・攻撃・アイテム]
★ Tile / Area                     タイルの色と持ち主 / エリア占領
★ EnergyBullet / PaintMine / ShockwaveItem / ItemObject
★ CameraController                見下ろしカメラ

[オンライン・進行]  ※ ☆ はすべて AI が実装
☆ NetworkManager      Photon への接続・ルーム番号での入室・解散処理
☆ PlayerSession       Ready 状態と赤/青の割り当て
☆ MatchingController / RoomNumberPanel / TitleController
☆ GameManager         試合の進行(待機 → カウントダウン → 試合中 → 終了)と勝敗判定
☆ TileManager         全タイルの持ち主を同期
☆ ItemManager / RespawnManager / UIManager / AudioManager / MenuController
```

### 自分で実装したゲームプレイ

#### 1. プレイヤーの状態管理と移動

`PlayerController` で `Normal / Attacking / Knockback` の状態を `enum` で管理し、状態によって受け付ける操作を切り替えています。攻撃中やノックバック中は移動や次の攻撃を受け付けず、ノックバックは「着地したら `Normal` に戻る」ようにしました。
移動は `CharacterController` と自前の重力計算で行い、ダッシュ中はスタミナを消費し、ボタンを離すと回復します。

```csharp
// ノックバック:攻撃した位置から離れる向きに、水平方向と上方向の速度を与える
public void StartKnockback(Vector3 attackerPosition, float power, float upPower)
{
    if (currentState == PlayerState.Knockback) return;
    currentState = PlayerState.Knockback;

    Vector3 direction = transform.position - attackerPosition;
    direction.y = 0;
    direction.Normalize();

    knockbackVelocity = direction * power;
    verticalVelocity = upPower;
}
```

#### 2. 3 種類の攻撃

| 攻撃 | 仕組み |
|------|--------|
| パンチ | アニメーションイベントで当たり判定を開始し、UniTask で一定時間 `Physics.OverlapBox` を調べる。`HashSet` で同じ相手に何度も当たらないようにした |
| チャージショット | ボタンを押している時間で溜め率(0〜1)を計算し、弾の大きさ・ダメージ・ノックバック・撃った後の硬直を `Mathf.Lerp` で決める |
| 地雷 | 踏まれると周囲のタイルを塗り、踏んだ相手を吹き飛ばす。置ける数には上限があり、`Queue` で古いものから消える |

```csharp
// 溜め率に応じて、撃った後の硬直(後隙)も長くなる
float chargeRate = chargeTime / maxChargeTime;
float time = Mathf.Lerp(0, shotRecoveryTime, chargeRate);
AttackRecoveryAsync(time).Forget();
```

#### 3. タイルを塗る仕組み

キャラクターの足元を `Physics.OverlapBox` で調べ、範囲内の `Tile` を自分の色に塗ります。塗り範囲アップのアイテムを取っている間は範囲が 3 倍になり、攻撃中やノックバック中は塗れません。

```csharp
Vector3 halfExtents = playerStatus.PaintRange / 2f;
if (playerStatus.IsPaintRangeExpanded) halfExtents *= 3f;
if (playerController.CurrentState != PlayerController.PlayerState.Normal) return;

foreach (Collider hit in Physics.OverlapBox(center, halfExtents))
{
    Tile tile = hit.GetComponent<Tile>();
    if (tile == null) continue;
    tile.Paint(playerStatus.PlayerId, playerStatus.PlayerColor);
}
```

`Tile` は持ち主の ID を持ち、色が変わったときにだけマテリアルの色を変えて、塗りのパーティクルを再生します。

#### 4. アイテム

| アイテム | 効果 |
|----------|------|
| ダッシュ | 一定時間、スタミナを消費せずにダッシュできる |
| 塗り範囲 | 一定時間、塗り範囲が 3 倍になる |
| 衝撃波 | ストックして好きなときに使う。周囲を一気に塗り、近くの相手を吹き飛ばす |

効果の残り時間は `PlayerInventory` が管理し、時間が切れたら `PlayerStatus` のフラグを戻します。

#### 5. エリア占領

`Area` は複数のタイルをまとめたもので、一方の色の割合が一定以上になると、エリア全体がその色に塗り替わります。割合が一定以下まで下がると占領が解除されます。
(オンライン化はまだ行っていません)

### AI が実装したオンライン化

Photon Fusion 2 の **Shared モード** を使い、上のオフライン版のスクリプトを AI が同期対応させました。主な内容は次のとおりです。

| 機能 | 内容 |
|------|------|
| 既存スクリプトの同期対応 | `MonoBehaviour` を `NetworkBehaviour` に変え、HP・状態・アイテムの残り時間などを `[Networked]` に。弾や地雷は `Instantiate` の代わりに `Runner.Spawn` で生成 |
| 攻撃のヒット | 相手のキャラは相手の PC しか動かせないため、`RPC_ReceiveHit` で相手の PC にノックバックとダメージを依頼する |
| タイルの同期 | 全タイルの持ち主を `TileManager` の `NetworkArray<byte>` 1 本で管理し、書き換えはマスタークライアントが行う |
| マッチング | 4 桁のルーム番号で同じ部屋に入る。Ready の管理、満員・相手の退出・通信切断時の処理 |
| 試合進行 | `GameManager` が待機 → カウントダウン → 試合中 → 終了を管理し、タイル数で勝敗を判定 |
| アイテム出現 | マスタークライアントが重み付き抽選で出現させ、先に触れた 1 人だけに渡す |
| リスポーン | HP 0 または落下で、リスポーン地点へワープし一定時間動けなくなる |
| その他 | HUD・結果画面・メニュー、BGM / SE、1 台の PC で 2 人分をテストするための入力デバイスの切り替え、ステージ制作用のエディタ拡張 |

---

## こだわり・工夫

### 状態(enum)で操作を整理した

- **課題:** 攻撃中に移動できてしまう、ノックバック中に攻撃できてしまうなど、操作どうしがぶつかって動きが不自然になった。
- **解決:** プレイヤーの状態を `enum` で持ち、各操作の最初に「今の状態でこの操作ができるか」を確認するようにした。ノックバックは着地を終わりの条件にした。
- **設計意図:** フラグを何個も持つより、「今どの状態か」が 1 つに決まる方が、操作を増やしたときに考えることが少なくて済む。この作りのおかげで、オンライン化のときもリスポーン中(`Respawning`)の状態を追加するだけで無敵時間を作れた。

### チャージショットの「溜め」にリスクを持たせた

- **課題:** 溜めるほど強いだけだと、常に最大まで溜めて撃つのが一番強くなってしまう。
- **解決:** 溜め率で弾の大きさ・威力・ノックバックだけでなく、**撃った後の硬直** も長くなるようにした。また、溜めている途中で攻撃を受けると溜めが消える。
- **設計意図:** 「すぐ撃って牽制するか、隙を覚悟して大きい弾を撃つか」を選ぶ駆け引きを作りたかった。

### 地雷の数に上限を付けた

- **課題:** 地雷を無制限に置けると、ステージが地雷だらけになり、相手が動けなくなる。
- **解決:** 置いた地雷を `Queue` で管理し、上限を超えたら一番古い地雷から消えるようにした。
- **設計意図:** 置きっぱなしにするより、相手の動きを読んで置き直す方が有利になるようにした。

### オンライン化で学んだこと

オンライン化のコードは AI が書いていますが、動かしながら次のことを理解しました。

- **State Authority(書き込む権限)**:Shared モードでは、自分のキャラは自分の PC しか書き換えられない。そのため、相手にダメージを与えるときは相手の PC に RPC で「ダメージを受けて」と依頼する
- **取り合いになるものは 1 か所で決める**:タイルやアイテムのように 2 人が同時に触れる可能性があるものは、マスタークライアントが決めることで画面ごとのずれを防いでいる
- **`[Networked]` と RPC の使い分け**:HP や状態のように「今の値」を共有したいものは `[Networked]`、「ダメージを与える」のような一度きりの出来事は RPC
- **1 台の PC でのテスト**:Multiplayer Play Mode や ParrelSync を使い、エディタを 2 つ起動して確認する方法

### 今後の課題

- [ ] オンライン同期の仕組みを理解し、AI に頼らず自分で修正・機能追加ができるようになる
- [ ] ステージ制作の完成(地形・落下ポイントの配置)
- [ ] エリア占領(`Area`)のオンライン対応
- [ ] 回復・攻撃力アップ・ジャンプ強化アイテム(`ItemType` に定義済み)の実装
- [ ] 衝撃波アイテムのエフェクトを相手の画面にも表示する
- [ ] 結果画面・HUD の演出強化
- [ ] 使っていないスクリプト・テスト用シーンの整理

---

## ディレクトリ構成

```
Assets/
├── Animations/           # キャラクターのアニメーション・Animator
├── Art/                  # UI 用スプライト(HP バーなど)
├── Font/                 # 日本語フォント(TextMesh Pro 用 SDF)
├── Input/                # Input Actions と自動生成クラス
├── Materials/            # タイル・キャラクター等のマテリアル
├── Music/                # 使用している BGM / SE と AudioMixer
├── Prefabs/
│   ├── Attacks/          # 射撃弾・地雷・衝撃波
│   ├── Camera/           # 見下ろしカメラ
│   ├── Characters/       # 赤 / 青キャラクター(ネットワーク用 Variant)
│   ├── Effect/           # 塗り・ダッシュのエフェクト
│   ├── Items/            # フィールドに出現するアイテム
│   ├── Network/          # PlayerSession
│   ├── Stage/            # タイル・エリア
│   └── SystemUI.prefab   # シーン共通のメニュー UI
├── Scenes/
│   ├── TitleScene.unity      # タイトル(起動シーン)
│   ├── MatchingScene.unity   # ルーム番号入力・待機
│   ├── GameScene.unity       # 対戦
│   └── NetworkTestScene.unity# 通信の単体テスト用
└── Scripts/
    ├── Attacks/          # EnergyBullet(チャージショット), PaintMine(地雷)
    ├── Camera/           # CameraController(追従カメラ)
    ├── GamePlay System/  # TilePaintSystem(塗り), PlayerNetworkSetup, ResultController
    ├── Items/            # ItemObject(拾う処理), ShockwaveItem, ItemType
    ├── Manager/          # GameManager, NetworkManager, TileManager, ItemManager,
    │                     # RespawnManager, UIManager, AudioManager
    ├── Matching/         # MatchingController, RoomNumberPanel, PlayerSession,
    │                     # PlayerSpawner, TitleController, InputDeviceFilter
    ├── Music/            # PlayerSound, UISound, SceneBGM, MatchResultSound, VolumeSlider
    ├── Player/           # PlayerController, PlayerStatus, PlayerInventory,
    │                     # PlayerInputHandler, PlayerAnimationController ほか
    ├── Stage/            # Tile, Area, TileGridBuilder(エディタ拡張)
    ├── Test/             # 入力確認用のテストスクリプト
    └── UI/               # MenuController, UISelectionKeeper(パッド操作用の選択維持)
```

外部アセットは [使用アセット](#使用アセット) を参照してください。

---

## スクリーンショット
  <img src="Images/colorhunters-1.png" alt="ColorHuntersのプレイ画面" width="700">
  <img src="Images/colorhunters-2.png" alt="ColorHuntersのプレイ画面" width="700">

---

## 使用アセット

| 素材名 | 提供元 | 用途 | ライセンス |
|--------|--------|------|------------|
| Photon Fusion 2 | Exit Games | オンライン通信 | Photon SDK License |
| UniTask | Cysharp | 非同期処理 | MIT License |
| ParrelSync | VeriorPies | 1 台の PC でのマルチプレイ検証 | MIT License |
| FREE Low Poly Human(LowPoly Characters) | *(記入)* | プレイヤーキャラクター | Unity Asset Store EULA |
| Particle Pack | Unity Technologies | エフェクト | Unity Asset Store EULA |
| BTM Items Gems | *(記入)* | アイテムのモデル | Unity Asset Store EULA |
| 8Bit Music - 062022 | GWriterStudio | BGM | Unity Asset Store EULA |
| Action RPG Battle Music | *(記入)* | BGM | Unity Asset Store EULA |
| Casual Game Sounds U6 | *(記入)* | SE | 同梱の license.pdf に準拠 |
| Deadly Kombat Free version | *(記入)* | 打撃 SE | Unity Asset Store EULA |
| *(フォント名を記入)* | *(記入)* | UI フォント(`font_1_kokumr`) | *(記入)* |

本プロジェクトに含まれるサードパーティアセットは、各提供元のライセンスに従います。
