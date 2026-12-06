using System.Text;
using TMPro;
using UnityEngine;

// マッチング待機画面
// ・シーンに入ったら接続し、状況を表示する
// ・決定ボタン(Submit)で Ready を切り替える
// ・戻るボタン(Cancel)で部屋を出てタイトルに戻る
// ・マスタークライアントは「2人そろって2人とも Ready」ならゲームシーンへ切り替える
public class MatchingController : MonoBehaviour
{
    [SerializeField] private TMP_Text statusText;          // 状況を表示するテキスト
    [SerializeField] private int requiredPlayers = 2;      //【追加】何人そろったら始められるか
    [SerializeField] private int gameSceneBuildIndex = 2;  //【追加】ゲームシーンの Build Profiles 上の番号

    private PlayerInputActions inputActions;
    private bool isLoadingGame;           //【追加】二重にシーンを切り替えないためのフラグ
    private bool hasResetReady;           //【追加】この画面に来てから Ready をリセットしたか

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

    private void Start()
    {
        NetworkManager networkManager = NetworkManager.Instance;
        if (networkManager == null)
        {
            Debug.LogError("NetworkManager がありません。MatchingScene に NetworkManager を置いてください");
            return;
        }

        // まだ接続していなければ接続する
        // (試合のあとでこのシーンに戻ってきたときは、すでに接続しているので何もしない)
        if (networkManager.State != NetworkManager.ConnectionState.Connected &&
            networkManager.State != NetworkManager.ConnectionState.Connecting)
        {
            networkManager.StartShared();
        }
    }

    private void Update()
    {
        NetworkManager networkManager = NetworkManager.Instance;
        if (networkManager == null) return;

        PlayerSession local = PlayerSession.Local;

        //【追加】この画面に来たら、自分の Ready を Not Ready に戻す(試合のあとに戻ってきたとき用)
        if (!hasResetReady && local != null)
        {
            local.SetReady(false);
            hasResetReady = true;
        }

        //【追加】決定ボタンで Ready を切り替える
        if (local != null && !isLoadingGame && inputActions.UI.Submit.WasPressedThisFrame())
        {
            local.SetReady(!local.IsReady);
        }

        // 戻るボタンで部屋を出てタイトルへ
        if (!isLoadingGame && inputActions.UI.Cancel.WasPressedThisFrame())
        {
            networkManager.LeaveToTitle();
            return;
        }

        //【追加】マスタークライアントだけが、開始できるかを確認してゲームシーンへ切り替える
        if (!isLoadingGame && networkManager.IsMasterClient && PlayerSession.AreAllReady(requiredPlayers))
        {
            isLoadingGame = true;
            networkManager.LoadNetworkScene(gameSceneBuildIndex);
        }

        if (statusText != null)
        {
            statusText.text = BuildStatusText(networkManager);
        }
    }

    private string BuildStatusText(NetworkManager networkManager)
    {
        switch (networkManager.State)
        {
            case NetworkManager.ConnectionState.Connecting:
                return "接続中...";

            case NetworkManager.ConnectionState.Connected:
                var sb = new StringBuilder();
                sb.AppendLine($"部屋: {networkManager.SessionName}  ({networkManager.PlayerCount}/{requiredPlayers})");
                sb.AppendLine();

                //【追加】全員の Ready の状態を表示する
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

                sb.AppendLine();
                sb.AppendLine(isLoadingGame ? "ゲームを開始します..." : "決定: Ready 切り替え   戻る: タイトルへ");
                return sb.ToString();

            case NetworkManager.ConnectionState.Failed:
                return $"接続に失敗しました ({networkManager.LastError})\n\n戻る: タイトルへ";

            default:
                return "未接続\n\n戻る: タイトルへ";
        }
    }
}
