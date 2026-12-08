using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// マッチング待機画面
//【変更】入っただけでは接続しない。決定ボタンでマッチングを開始する
//        (ルーム番号を実装したら、「ルーム番号の入力画面へ進む」に置き換える)
// ・未接続:決定 = マッチング開始 / 戻る = タイトルへ
// ・接続中(部屋の中):決定 = Ready の切り替え / 戻る = 部屋を抜ける(解散)
// ・マスタークライアントは「2人そろって2人とも Ready」ならゲームシーンへ切り替える
public class MatchingController : MonoBehaviour
{
    [SerializeField] private TMP_Text statusText;          // 状況を表示するテキスト
    [SerializeField] private int requiredPlayers = 2;      // 何人そろったら始められるか
    [SerializeField] private int gameSceneBuildIndex = 2;  // ゲームシーンの Build Profiles 上の番号
    [SerializeField] private string titleSceneName = "TitleScene"; //【追加】

    private PlayerInputActions inputActions;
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

    //【変更】Start での自動接続はやめた(決定ボタンで接続する)

    private void Update()
    {
        NetworkManager networkManager = NetworkManager.Instance;
        if (networkManager == null) return;

        switch (networkManager.State)
        {
            case NetworkManager.ConnectionState.Disconnected:
            case NetworkManager.ConnectionState.Failed:
                UpdateNotConnected(networkManager);
                break;

            case NetworkManager.ConnectionState.Connected:
                UpdateInRoom(networkManager);
                break;

                // Connecting(接続中)は待つだけ
        }

        if (statusText != null)
        {
            statusText.text = BuildStatusText(networkManager);
        }
    }

    //【追加】未接続のとき:決定でマッチング開始、戻るでタイトルへ
    private void UpdateNotConnected(NetworkManager networkManager)
    {
        if (inputActions.UI.Submit.WasPressedThisFrame())
        {
            hasResetFlags = false;
            isLoadingGame = false;
            networkManager.StartShared();
        }
        else if (inputActions.UI.Cancel.WasPressedThisFrame())
        {
            SceneManager.LoadScene(titleSceneName);
        }
    }

    // 部屋にいるとき:決定で Ready の切り替え、戻るで部屋を抜ける
    private void UpdateInRoom(NetworkManager networkManager)
    {
        PlayerSession local = PlayerSession.Local;

        // この画面に来たら、自分の Ready と WantsReturn を戻す(試合のあとに戻ってきたとき用)
        if (!hasResetFlags && local != null)
        {
            local.ResetFlags();
            hasResetFlags = true;
        }

        // 決定ボタンで Ready を切り替える
        if (local != null && !isLoadingGame && inputActions.UI.Submit.WasPressedThisFrame())
        {
            local.SetReady(!local.IsReady);
        }

        //【変更】戻るボタンで部屋を抜ける(相手の画面でも部屋が解散される)
        if (!isLoadingGame && inputActions.UI.Cancel.WasPressedThisFrame())
        {
            networkManager.LeaveMatch(NetworkManager.LeaveReason.SelfLeft);
            return;
        }

        // マスタークライアントだけが、開始できるかを確認してゲームシーンへ切り替える
        if (!isLoadingGame && networkManager.IsMasterClient && PlayerSession.AreAllReady(requiredPlayers))
        {
            isLoadingGame = true;
            networkManager.LoadNetworkScene(gameSceneBuildIndex);
        }
    }

    private string BuildStatusText(NetworkManager networkManager)
    {
        var sb = new StringBuilder();

        switch (networkManager.State)
        {
            case NetworkManager.ConnectionState.Disconnected:
                //【追加】解散したときの理由を表示する
                string message = networkManager.GetLeaveMessage();
                if (!string.IsNullOrEmpty(message))
                {
                    sb.AppendLine(message);
                    sb.AppendLine();
                }
                sb.AppendLine("決定: マッチング開始   戻る: タイトルへ");
                break;

            case NetworkManager.ConnectionState.Connecting:
                sb.AppendLine("接続中...");
                break;

            case NetworkManager.ConnectionState.Connected:
                sb.AppendLine($"部屋: {networkManager.SessionName}  ({networkManager.PlayerCount}/{requiredPlayers})");
                sb.AppendLine();

                // 全員の Ready の状態を表示する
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
                sb.AppendLine(isLoadingGame ? "ゲームを開始します..." : "決定: Ready 切り替え   戻る: 部屋を抜ける");
                break;

            case NetworkManager.ConnectionState.Failed:
                sb.AppendLine($"接続に失敗しました ({networkManager.LastError})");
                sb.AppendLine();
                sb.AppendLine("決定: もう一度マッチング   戻る: タイトルへ");
                break;
        }

        return sb.ToString();
    }
}
