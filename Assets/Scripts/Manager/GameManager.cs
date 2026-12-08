using System.Linq;
using Fusion;
using UnityEngine;

// 試合の進行(待機 → カウントダウン → 試合中 → 終了)を管理する
// シーンに1つ置き、NetworkObject を付けること(Is Master Client Object にチェック)
// 進行を決めるのはマスタークライアントだけで、結果は [Networked] で全員に配られる
public class GameManager : NetworkBehaviour
{
    public enum GamePhase
    {
        Waiting,   // プレイヤーがそろうのを待っている
        Countdown, // 開始前のカウントダウン
        Playing,   // 試合中
        Finished,  // 試合終了
    }

    public static GameManager Instance { get; private set; }

    [SerializeField] private int requiredPlayers = 2;   // 何人そろったら始めるか(1人でテストするときは1にする)
    [SerializeField] private float countdownTime = 3f;  // カウントダウンの秒数
    [SerializeField] private float matchTime = 90f;     // 試合時間(秒)
    [SerializeField] private bool showDebugGUI = true;  // 画面左上に簡易表示を出すか(UIができたらオフにする)

    // 今の段階。変わったら全員の画面で OnPhaseChanged が呼ばれる
    [Networked, OnChangedRender(nameof(OnPhaseChanged))]
    public GamePhase Phase { get; set; }

    // カウントダウンや試合時間のタイマー
    [Networked] private TickTimer PhaseTimer { get; set; }

    // 試合結果(試合終了時にマスタークライアントが書き込む)
    [Networked] public int FinalScore0 { get; set; }
    [Networked] public int FinalScore1 { get; set; }
    [Networked] public int WinnerId { get; set; } // -1 = 引き分け

    // 試合中かどうか(操作できるかの判定に使う)
    public bool IsPlaying => Object != null && Object.IsValid && Phase == GamePhase.Playing;

    // 今の段階の残り時間(秒)
    public float RemainingTime
    {
        get
        {
            if (Object == null || !Object.IsValid) return 0f;
            return PhaseTimer.RemainingTime(Runner) ?? 0f;
        }
    }

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // 進行の管理はマスタークライアント(StateAuthority)だけが行う
    public override void FixedUpdateNetwork()
    {
        if (!HasStateAuthority) return;

        switch (Phase)
        {
            case GamePhase.Waiting:
                // 必要な人数がそろったらカウントダウン開始
                if (Runner.ActivePlayers.Count() >= requiredPlayers)
                {
                    Phase = GamePhase.Countdown;
                    PhaseTimer = TickTimer.CreateFromSeconds(Runner, countdownTime);
                }
                break;

            case GamePhase.Countdown:
                if (PhaseTimer.Expired(Runner))
                {
                    Phase = GamePhase.Playing;
                    PhaseTimer = TickTimer.CreateFromSeconds(Runner, matchTime);
                }
                break;

            case GamePhase.Playing:
                if (PhaseTimer.Expired(Runner))
                {
                    FinishMatch();
                }
                break;
        }
    }

    // 試合終了:タイルの数を数えて勝者を決める(マスタークライアントで実行)
    private void FinishMatch()
    {
        TileManager tileManager = TileManager.Instance;
        FinalScore0 = tileManager != null ? tileManager.GetOwnedTileCount(0) : 0;
        FinalScore1 = tileManager != null ? tileManager.GetOwnedTileCount(1) : 0;

        if (FinalScore0 > FinalScore1) WinnerId = 0;
        else if (FinalScore1 > FinalScore0) WinnerId = 1;
        else WinnerId = -1;

        PhaseTimer = TickTimer.None;
        Phase = GamePhase.Finished;
    }

    // Phase が変わったときに全員の画面で呼ばれる
    private void OnPhaseChanged()
    {
        Debug.Log($"[Game] Phase = {Phase}");

        if (Phase == GamePhase.Finished)
        {
            string winner = WinnerId == 0 ? "赤の勝ち" : WinnerId == 1 ? "青の勝ち" : "引き分け";
            Debug.Log($"[Game] 試合終了 赤:{FinalScore0} 青:{FinalScore1} → {winner}");
        }
    }

    // UIができるまでの簡易表示
    private void OnGUI()
    {
        if (!showDebugGUI || Object == null || !Object.IsValid) return;

        GUIStyle style = new GUIStyle(GUI.skin.label) { fontSize = 24 };
        string text;

        switch (Phase)
        {
            case GamePhase.Waiting:
                text = $"プレイヤー待ち ({Runner.ActivePlayers.Count()}/{requiredPlayers})";
                break;
            case GamePhase.Countdown:
                text = $"開始まで {Mathf.CeilToInt(RemainingTime)}";
                break;
            case GamePhase.Playing:
                int red = TileManager.Instance != null ? TileManager.Instance.GetOwnedTileCount(0) : 0;
                int blue = TileManager.Instance != null ? TileManager.Instance.GetOwnedTileCount(1) : 0;
                text = $"残り {Mathf.CeilToInt(RemainingTime)}秒   赤 {red} : 青 {blue}";
                break;
            default:
                string winner = WinnerId == 0 ? "赤の勝ち!" : WinnerId == 1 ? "青の勝ち!" : "引き分け";
                //【追加】何人が「戻る」を押したか
                int returnCount = 0;
                foreach (PlayerSession session in PlayerSession.All)
                {
                    if (session.WantsReturn) returnCount++;
                }
                text = $"試合終了  赤 {FinalScore0} : 青 {FinalScore1}  {winner}\n決定ボタン: 待機画面へ ({returnCount}/{PlayerSession.All.Count})";
                break;
        }

        GUI.Label(new Rect(20, 60, 800, 40), text, style);
    }
}
