using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// マッチング待機画面
//【変更】ボタン方式にした。状態ごとにパネルを切り替える
// ・未接続/失敗:[マッチング開始] [タイトルへ]   戻るボタン = タイトルへ
// ・接続中     :表示のみ
// ・部屋の中   :[Ready / Ready 解除] [部屋を抜ける]   戻るボタン = 部屋を抜ける
// ・マスタークライアントは「2人そろって2人とも Ready」ならゲームシーンへ切り替える
public class MatchingController : MonoBehaviour
{
    [Header("パネル")]
    [SerializeField] private GameObject notConnectedPanel; // 未接続・接続失敗のとき
    [SerializeField] private GameObject connectingPanel;   // 接続中
    [SerializeField] private GameObject roomPanel;         // 部屋の中

    [Header("表示")]
    [SerializeField] private TMP_Text messageText;          // 未接続パネルのメッセージ
    [SerializeField] private TMP_Text startButtonLabel;     // [マッチング開始] ボタンの文字
    [SerializeField] private TMP_Text roomStatusText;       // 部屋パネルの状況表示
    [SerializeField] private TMP_Text readyButtonLabel;     // [Ready] ボタンの文字
    [SerializeField] private Button readyButton;
    [SerializeField] private Button leaveButton;

    [Header("設定")]
    [SerializeField] private int requiredPlayers = 2;      // 何人そろったら始められるか
    [SerializeField] private int gameSceneBuildIndex = 2;  // ゲームシーンの Build Profiles 上の番号
    [SerializeField] private string titleSceneName = "TitleScene";

    private PlayerInputActions inputActions; // 戻るボタン(Cancel)を見るためだけに使う
    private bool isLoadingGame;  // 二重にシーンを切り替えないためのフラグ
    private bool hasResetFlags;  // この画面に来てから Ready をリセットしたか

    private void Awake()
    {
        inputActions = new PlayerInputActions();
    }

    private void OnEnable()
    {
        inputActions.UI.Enable();
        InputDeviceFilter.Apply(inputActions);
    }

    private void OnDisable()
    {
        inputActions.UI.Disable();
    }

    private void OnDestroy()
    {
        inputActions.Dispose();
    }

    private void Update()
    {
        NetworkManager networkManager = NetworkManager.Instance;
        if (networkManager == null) return;

        NetworkManager.ConnectionState state = networkManager.State;

        // 状態に合わせてパネルを切り替える
        bool notConnected = state == NetworkManager.ConnectionState.Disconnected ||
                            state == NetworkManager.ConnectionState.Failed;
        SetActiveIfChanged(notConnectedPanel, notConnected);
        SetActiveIfChanged(connectingPanel, state == NetworkManager.ConnectionState.Connecting);
        SetActiveIfChanged(roomPanel, state == NetworkManager.ConnectionState.Connected);

        if (notConnected)
        {
            UpdateNotConnected(networkManager);
        }
        else if (state == NetworkManager.ConnectionState.Connected)
        {
            UpdateInRoom(networkManager);
        }
    }

    // ===== 未接続・接続失敗 =====

    private void UpdateNotConnected(NetworkManager networkManager)
    {
        if (messageText != null)
        {
            messageText.text = networkManager.State == NetworkManager.ConnectionState.Failed
                ? $"接続に失敗しました ({networkManager.LastError})"
                : networkManager.GetLeaveMessage();
        }
        if (startButtonLabel != null)
        {
            startButtonLabel.text = networkManager.State == NetworkManager.ConnectionState.Failed
                ? "もう一度マッチング"
                : "マッチング開始";
        }

        // 戻るボタンでタイトルへ(メニューが開いているときは、メニューの「戻る」として使われるので無視)
        if (!MenuController.IsOpen && inputActions.UI.Cancel.WasPressedThisFrame())
        {
            OnTitleButton();
        }
    }

    // [マッチング開始] ボタンの onClick に設定する
    // (ルーム番号を実装したら、ここで「ルーム番号の入力画面」を開くように変える)
    public void OnStartMatchingButton()
    {
        NetworkManager networkManager = NetworkManager.Instance;
        if (networkManager == null) return;

        hasResetFlags = false;
        isLoadingGame = false;
        networkManager.StartShared();
    }

    // [タイトルへ] ボタンの onClick に設定する
    public void OnTitleButton()
    {
        NetworkManager networkManager = NetworkManager.Instance;
        if (networkManager != null &&
            (networkManager.State == NetworkManager.ConnectionState.Connected ||
             networkManager.State == NetworkManager.ConnectionState.Connecting))
        {
            return; // 接続中・部屋の中ではタイトルに戻らない(先に部屋を抜ける)
        }
        SceneManager.LoadScene(titleSceneName);
    }

    // ===== 部屋の中 =====

    private void UpdateInRoom(NetworkManager networkManager)
    {
        PlayerSession local = PlayerSession.Local;

        // この画面に来たら、自分の Ready と WantsReturn を戻す(試合のあとに戻ってきたとき用)
        if (!hasResetFlags && local != null)
        {
            local.ResetFlags();
            hasResetFlags = true;
        }

        // 戻るボタンで部屋を抜ける(メニューが開いているときは無視)
        if (!isLoadingGame && !MenuController.IsOpen && inputActions.UI.Cancel.WasPressedThisFrame())
        {
            OnLeaveButton();
            return;
        }

        // マスタークライアントだけが、開始できるかを確認してゲームシーンへ切り替える
        if (!isLoadingGame && networkManager.IsMasterClient && PlayerSession.AreAllReady(requiredPlayers))
        {
            isLoadingGame = true;
            networkManager.LoadNetworkScene(gameSceneBuildIndex);
        }

        // ゲーム開始の準備中はボタンを押せなくする
        if (readyButton != null) readyButton.interactable = !isLoadingGame && local != null;
        if (leaveButton != null) leaveButton.interactable = !isLoadingGame;

        // ボタンの文字を Ready の状態に合わせる
        if (readyButtonLabel != null && local != null)
        {
            readyButtonLabel.text = local.IsReady ? "Ready 解除" : "Ready";
        }

        if (roomStatusText != null)
        {
            roomStatusText.text = BuildRoomStatus(networkManager);
        }
    }

    // [Ready] ボタンの onClick に設定する
    public void OnReadyButton()
    {
        PlayerSession local = PlayerSession.Local;
        if (local == null || isLoadingGame) return;
        local.SetReady(!local.IsReady);
    }

    // [部屋を抜ける] ボタンの onClick に設定する
    public void OnLeaveButton()
    {
        NetworkManager networkManager = NetworkManager.Instance;
        if (networkManager == null || isLoadingGame) return;
        networkManager.LeaveMatch(NetworkManager.LeaveReason.SelfLeft);
    }

    private string BuildRoomStatus(NetworkManager networkManager)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"部屋: {networkManager.SessionName}  ({networkManager.PlayerCount}/{requiredPlayers})");
        sb.AppendLine();

        foreach (PlayerSession session in PlayerSession.All)
        {
            string you = session == PlayerSession.Local ? "(あなた)" : "";
            string ready = session.IsReady ? "Ready" : "Not Ready";
            sb.AppendLine($"{session.ColorName}{you}: {ready}");
        }
        if (PlayerSession.All.Count < requiredPlayers)
        {
            sb.AppendLine("相手を待っています...");
        }
        if (isLoadingGame)
        {
            sb.AppendLine();
            sb.AppendLine("ゲームを開始します...");
        }
        return sb.ToString();
    }

    // 表示・非表示が変わるときだけ切り替える(毎フレーム SetActive すると、
    // パネルを開いたときの「最初の項目を選ぶ」処理が何度も動いてしまうため)
    private static void SetActiveIfChanged(GameObject target, bool active)
    {
        if (target != null && target.activeSelf != active)
        {
            target.SetActive(active);
        }
    }
}
