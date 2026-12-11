using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 【新規】ゲームシーンの表示を担当する(ゲームシーンの Canvas などに1つ置く)
// ・試合中の表示(HUD):残り時間と、赤・青それぞれの塗りポイント・HP・スタミナ・バフ・衝撃波の数
// ・カウントダウン:「3」「2」「1」「START!」
// ・結果画面:勝敗、スコア、「待機画面へ」を押した人数
//
// 値を読むだけで、何も書き込まない(同期の処理は GameManager などに任せる)
// ・試合の段階・残り時間・結果 … GameManager([Networked] なので全員同じ)
// ・スコア                     … TileManager([Networked] なので全員同じ)
// ・HP・スタミナ                … 各キャラの PlayerStatus([Networked])
// ・バフ・衝撃波の数            … 各キャラの PlayerInventory([Networked])
public class UIManager : MonoBehaviour
{
    // 1人分の表示(赤と青で1つずつ作る)
    [System.Serializable]
    private class PlayerPanel
    {
        public GameObject root;
        public TMP_Text youLabel;       // 「YOU」(自分のパネルだけに出す)
        public TMP_Text scoreText;      // 塗りポイント
        public Image hpFill;            // HPバー(Image Type = Filled)
        public Image staminaFill;       // スタミナバー(Image Type = Filled)
        public TMP_Text buffText;       // バフの状態
        public TMP_Text shockwaveText;  // 衝撃波の数
    }

    [Header("待機中")]
    [SerializeField] private GameObject waitingRoot;        // 「プレイヤーを待っています」の表示

    [Header("カウントダウン")]
    [SerializeField] private GameObject countdownRoot;
    [SerializeField] private TMP_Text countdownText;
    [SerializeField] private float startTextDuration = 1f;  // 「START!」を出しておく秒数

    [Header("試合中の表示(HUD)")]
    [SerializeField] private GameObject hudRoot;
    [SerializeField] private TMP_Text timeText;             // 残り時間
    [SerializeField] private PlayerPanel[] playerPanels = new PlayerPanel[2]; // [0]=赤, [1]=青

    [Header("結果画面")]
    [SerializeField] private GameObject resultRoot;
    [SerializeField] private TMP_Text resultTitleText;      // 「赤の勝ち!」
    [SerializeField] private TMP_Text resultScoreText;      // 「赤 120 : 98 青」
    [SerializeField] private TMP_Text returnStatusText;     // 「決定ボタンで待機画面へ (1/2)」

    private readonly PlayerStatus[] statuses = new PlayerStatus[2];        // [0]=赤, [1]=青 のキャラ
    private readonly PlayerInventory[] inventories = new PlayerInventory[2];
    private GameManager.GamePhase lastPhase = GameManager.GamePhase.Waiting;
    private float startTextTimer;           // 「START!」を出している残り時間

    private void Start()
    {
        // 最初は全部隠しておく
        SetActive(waitingRoot, false);
        SetActive(countdownRoot, false);
        SetActive(hudRoot, false);
        SetActive(resultRoot, false);
    }

    private void Update()
    {
        GameManager gameManager = GameManager.Instance;
        if (gameManager == null || gameManager.Object == null || !gameManager.Object.IsValid) return;

        GameManager.GamePhase phase = gameManager.Phase;

        // 試合が始まった瞬間に「START!」を出す
        if (phase == GameManager.GamePhase.Playing && lastPhase != GameManager.GamePhase.Playing)
        {
            startTextTimer = startTextDuration;
        }
        lastPhase = phase;
        if (startTextTimer > 0f) startTextTimer -= Time.deltaTime;

        // 段階に合わせて、出す画面を切り替える
        SetActive(waitingRoot, phase == GameManager.GamePhase.Waiting);
        SetActive(countdownRoot, phase == GameManager.GamePhase.Countdown || startTextTimer > 0f);
        SetActive(hudRoot, phase == GameManager.GamePhase.Countdown || phase == GameManager.GamePhase.Playing);
        SetActive(resultRoot, phase == GameManager.GamePhase.Finished);

        switch (phase)
        {
            case GameManager.GamePhase.Countdown:
                SetText(countdownText, Mathf.CeilToInt(gameManager.RemainingTime).ToString());
                UpdateHUD(gameManager, matchTimeOnly: true);
                break;

            case GameManager.GamePhase.Playing:
                if (startTextTimer > 0f) SetText(countdownText, "START!");
                UpdateHUD(gameManager, matchTimeOnly: false);
                break;

            case GameManager.GamePhase.Finished:
                UpdateResult(gameManager);
                break;
        }
    }

    // 試合中の表示を更新する
    private void UpdateHUD(GameManager gameManager, bool matchTimeOnly)
    {
        // 残り時間(カウントダウン中は、試合時間がまだ始まっていないので「--:--」)
        if (matchTimeOnly)
        {
            SetText(timeText, "--:--");
        }
        else
        {
            int seconds = Mathf.CeilToInt(gameManager.RemainingTime);
            SetText(timeText, $"{seconds / 60}:{seconds % 60:00}");
        }

        TileManager tileManager = TileManager.Instance;
        FindPlayers();

        for (int id = 0; id < playerPanels.Length && id < 2; id++)
        {
            UpdatePlayerPanel(playerPanels[id], id, tileManager);
        }
    }

    // 1人分の表示を更新する(id: 0=赤, 1=青)
    private void UpdatePlayerPanel(PlayerPanel panel, int id, TileManager tileManager)
    {
        if (panel == null) return;

        // 塗りポイント(塗ったタイルの枚数)
        int score = tileManager != null ? tileManager.GetOwnedTileCount(id) : 0;
        SetText(panel.scoreText, score.ToString());

        PlayerStatus status = statuses[id];
        PlayerInventory inventory = inventories[id];
        if (status == null) return; // まだキャラがいない(相手が入っていない など)

        SetActive(panel.youLabel != null ? panel.youLabel.gameObject : null, status.HasStateAuthority);

        if (panel.hpFill != null && status.MaxHP > 0f)
        {
            panel.hpFill.fillAmount = status.CurrentHP / status.MaxHP;
        }
        if (panel.staminaFill != null && status.MaxStamina > 0f)
        {
            panel.staminaFill.fillAmount = status.Stamina / status.MaxStamina;
        }

        // バフの状態(効果中のものだけ表示する)
        string buffs = "";
        if (inventory != null)
        {
            if (inventory.DashItemTime > 0f)
                buffs += $"ダッシュ無制限 {Mathf.CeilToInt(inventory.DashItemTime)}秒\n";
            if (inventory.PaintItemTime > 0f)
                buffs += $"塗り範囲アップ {Mathf.CeilToInt(inventory.PaintItemTime)}秒\n";
        }
        SetText(panel.buffText, buffs);
        SetText(panel.shockwaveText, $"衝撃波 ×{(inventory != null ? inventory.ShockwaveCount : 0)}");
    }

    // 結果画面を更新する
    private void UpdateResult(GameManager gameManager)
    {
        string title = gameManager.WinnerId == 0 ? "赤の勝ち!"
                     : gameManager.WinnerId == 1 ? "青の勝ち!"
                     : "引き分け";
        SetText(resultTitleText, title);
        SetText(resultScoreText, $"赤 {gameManager.FinalScore0}  :  {gameManager.FinalScore1} 青");

        // 「待機画面へ」を押した人数(PlayerSession がないテスト再生のときは出さない)
        if (PlayerSession.Local == null)
        {
            SetText(returnStatusText, "");
            return;
        }

        int returnCount = 0;
        foreach (PlayerSession session in PlayerSession.All)
        {
            if (session.WantsReturn) returnCount++;
        }

        string status = PlayerSession.Local.WantsReturn
            ? "相手を待っています"
            : "決定ボタンで待機画面へ";
        SetText(returnStatusText, $"{status}  ({returnCount}/{PlayerSession.All.Count})");
    }

    // 赤と青のキャラを探す(PlayerStatus の PlayerId で見分ける。見つかったら覚えておく)
    // キャラが消える(Despawn・リスポーンではない)と、覚えていたものは null になるので、また探す
    private void FindPlayers()
    {
        if (statuses[0] != null && statuses[1] != null) return;

        foreach (PlayerStatus status in FindObjectsByType<PlayerStatus>())
        {
            if (status.Object == null || !status.Object.IsValid) continue;

            int id = status.PlayerId;
            if (id < 0 || id >= 2) continue;

            statuses[id] = status;
            inventories[id] = status.GetComponent<PlayerInventory>();
        }
    }

    // 何度呼んでも重くならないように、変わるときだけ切り替える
    private static void SetActive(GameObject target, bool active)
    {
        if (target != null && target.activeSelf != active) target.SetActive(active);
    }

    private static void SetText(TMP_Text target, string text)
    {
        if (target != null && target.text != text) target.text = text;
    }
}
