using System;
using System.Collections.Generic;
using System.Linq;
using Fusion;
using Fusion.Sockets;
using UnityEngine;
using UnityEngine.SceneManagement;

// オンライン接続の窓口となるManager
//【変更】シーンをまたいで残り(DontDestroyOnLoad)、NetworkRunner はコードで作る
// ・マッチング待機シーンに置いておき、そこで StartShared() を呼んで接続する
// ・テストシーンを直接再生するときは autoStart と spawnPlayerOnJoin をオンにしておく
public class NetworkManager : MonoBehaviour, INetworkRunnerCallbacks
{
    public enum ConnectionState
    {
        Disconnected, // 接続していない
        Connecting,   // 接続中
        Connected,    // 接続済み(部屋に入っている)
        Failed,       // 接続に失敗した
    }

    //【追加】部屋を抜けた理由(マッチングシーンでメッセージを出すのに使う)
    public enum LeaveReason
    {
        None,           // まだ抜けていない
        SelfLeft,       // 自分で抜けた
        OpponentLeft,   // 相手が抜けた
        ConnectionLost, // 通信が切れた
    }

    //【追加】どこからでも参照できるようにする(1つだけ存在する)
    public static NetworkManager Instance { get; private set; }

    [Header("接続設定")]
    [SerializeField] private string defaultSessionName = "ColorHunters_Dev"; // ルーム番号を使わないとき(テスト再生)の仮の部屋名
    //【追加】ルーム番号の前に付ける文字。部屋名は「sessionPrefix + ルーム番号」になる
    // ゲームの中身を大きく変えたら v2, v3 … と変えると、古い版の人と同じ部屋に入らなくなる
    [SerializeField] private string sessionPrefix = "ColorHunters_v1_";
    [SerializeField] private int maxPlayers = 2;                            // 1部屋の最大人数
    [SerializeField] private string titleSceneName = "TitleScene";
    [SerializeField] private string matchingSceneName = "MatchingScene"; //【追加】解散したあとに戻るシーン

    [Header("マッチング用")]
    //【追加】接続したら生成する、自分の「席」(Ready と赤/青を持つ)
    [SerializeField] private NetworkPrefabRef playerSessionPrefab;

    [Header("テストシーンを直接再生するとき用")]
    [SerializeField] private bool autoStart = false;          // 再生したら自動で接続する
    [SerializeField] private bool spawnPlayerOnJoin = false;  // 参加したらすぐキャラを生成する
    // プレイヤーPrefab(0番目=赤, 1番目=青)
    [SerializeField] private NetworkPrefabRef[] playerPrefabs;
    [SerializeField] private Vector3[] spawnPoints = { new Vector3(0, 1, 0), new Vector3(3, 1, 0) };

    public NetworkRunner Runner { get; private set; }
    public ConnectionState State { get; private set; } = ConnectionState.Disconnected;
    public string LastError { get; private set; }
    //【追加】最後に部屋を抜けた理由
    public LeaveReason LastLeaveReason { get; private set; } = LeaveReason.None;
    //【追加】最後に入ろうとした部屋のルーム番号(仮の部屋名で入ったときは空)
    public string RoomNumber { get; private set; } = "";
    //【追加】最後に失敗した理由
    public ShutdownReason LastFailReason { get; private set; } = ShutdownReason.Ok;

    private bool isLeaving; //【追加】抜ける処理の途中か(二重に処理しないため)

    // 今の部屋にいる人数
    public int PlayerCount => (Runner != null && Runner.IsRunning) ? Runner.ActivePlayers.Count() : 0;
    //【追加】自分がマスタークライアントか(シーンの切り替えなどはマスタークライアントだけができる)
    public bool IsMasterClient => Runner != null && Runner.IsRunning && Runner.IsSharedModeMasterClient;
    // 今の部屋の名前
    public string SessionName => (Runner != null && Runner.SessionInfo != null) ? Runner.SessionInfo.Name : "";

    private void Awake()
    {
        //【追加】すでに NetworkManager があれば、あとから来た方は消える
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject); // シーンを切り替えても消えないようにする
    }

    private void Start()
    {
        if (Instance != this) return; // 消える予定の2つ目は何もしない

        if (autoStart)
        {
            StartShared();
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    //【追加】ルーム番号の部屋に参加する(同じ番号を入れた人どうしが同じ部屋に入る)
    public void StartWithRoomNumber(string roomNumber)
    {
        if (State == ConnectionState.Connecting || State == ConnectionState.Connected) return;
        StartShared(sessionPrefix + roomNumber);
        RoomNumber = roomNumber; // StartShared の中で消されるので、呼んだあとに入れる
    }

    //【変更】Sharedモードで部屋に参加する(sessionName を省略すると仮の部屋名を使う)
    public async void StartShared(string sessionName = null)
    {
        if (State == ConnectionState.Connecting || State == ConnectionState.Connected) return;
        RoomNumber = "";                     //【追加】ルーム番号は StartWithRoomNumber が入れ直す
        LastFailReason = ShutdownReason.Ok;  //【追加】

        State = ConnectionState.Connecting;
        LastError = "";
        LastLeaveReason = LeaveReason.None; //【追加】新しく接続するので、前回の理由は消す

        //【追加】NetworkRunner は接続のたびに新しく作る
        // (Shutdown すると GameObject ごと消えるので、使い回せない)
        GameObject runnerObject = new GameObject("NetworkRunner");
        DontDestroyOnLoad(runnerObject);
        Runner = runnerObject.AddComponent<NetworkRunner>();
        Runner.AddCallbacks(this); // 参加・退出などの通知をこのクラスで受け取る
        var sceneManager = runnerObject.AddComponent<NetworkSceneManagerDefault>();

        // 今いるシーンを、ネットワークで共有するシーンとして登録する
        var scene = SceneRef.FromIndex(SceneManager.GetActiveScene().buildIndex);
        var sceneInfo = new NetworkSceneInfo();
        if (scene.IsValid)
        {
            sceneInfo.AddSceneRef(scene, LoadSceneMode.Additive);
        }

        StartGameResult result;
        try
        {
            result = await Runner.StartGame(new StartGameArgs
            {
                GameMode = GameMode.Shared,
                SessionName = string.IsNullOrEmpty(sessionName) ? defaultSessionName : sessionName,
                PlayerCount = maxPlayers, // この人数を超えると入れない
                Scene = sceneInfo,
                SceneManager = sceneManager,
            });
        }
        catch (Exception e)
        {
            // StartGame の中でエラーが起きたときは「失敗」にする
            State = ConnectionState.Failed;
            LastError = e.Message;
            Debug.LogError($"[Network] 接続中にエラー: {e}");
            if (runnerObject != null) Destroy(runnerObject);
            Runner = null;
            return;
        }

        if (result.Ok)
        {
            State = ConnectionState.Connected;
            Debug.Log($"[Network] 接続成功 部屋={SessionName} LocalPlayer={Runner.LocalPlayer}");
        }
        else
        {
            State = ConnectionState.Failed;
            LastError = result.ShutdownReason.ToString();
            LastFailReason = result.ShutdownReason; //【追加】
            Runner = null; // 失敗した Runner は自動で消える
            Debug.LogError($"[Network] 接続失敗: {LastError}");
        }
    }

    //【追加】ネットワークで共有するシーンを切り替える(マスタークライアントだけが実行できる)
    // 呼ぶと、同じ部屋の全員が同じシーンに移る
    public void LoadNetworkScene(int buildIndex)
    {
        if (!IsMasterClient) return;
        Debug.Log($"[Network] シーンを切り替え buildIndex={buildIndex}");
        Runner.LoadScene(SceneRef.FromIndex(buildIndex));
    }

    //【変更】部屋を抜けて(解散して)、マッチングシーンに戻る
    // 自分で抜けるとき・相手が抜けたとき・通信が切れたとき、すべてここを通る
    public async void LeaveMatch(LeaveReason reason)
    {
        if (isLeaving) return; // すでに抜ける処理の途中
        isLeaving = true;
        LastLeaveReason = reason;
        Debug.Log($"[Network] 部屋を抜けます 理由={reason}");

        if (Runner != null)
        {
            await Runner.Shutdown(); // 切断(Runner の GameObject とネットワーク上のオブジェクトも片付く)
        }
        Runner = null;
        State = ConnectionState.Disconnected;
        PlayerSession.ClearAll(); // 念のため一覧を空にする

        isLeaving = false;
        SceneManager.LoadScene(matchingSceneName); // オフラインでマッチングシーンへ
    }

    //【追加】マッチングシーンからタイトルに戻る(接続していないとき用)
    public void ReturnToTitle()
    {
        if (State == ConnectionState.Connected || State == ConnectionState.Connecting) return;
        SceneManager.LoadScene(titleSceneName);
    }

    //【追加】理由をメッセージにする
    public string GetLeaveMessage()
    {
        switch (LastLeaveReason)
        {
            case LeaveReason.OpponentLeft: return "相手が退出したため、部屋を解散しました";
            case LeaveReason.ConnectionLost: return "通信が切断されました";
            default: return "";
        }
    }

    //【追加】接続に失敗した理由をメッセージにする
    public string GetFailMessage()
    {
        switch (LastFailReason)
        {
            case ShutdownReason.GameIsFull:
                return "この部屋は満員です。別のルーム番号を入れてください";
            default:
                return $"接続に失敗しました ({LastError})";
        }
    }

    // ===== INetworkRunnerCallbacks:Fusion からの通知 =====

    public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
    {
        Debug.Log($"[Network] PlayerJoined: {player} (自分={player == runner.LocalPlayer}) 人数={PlayerCount}");

        //【追加】自分が参加したら、自分の PlayerSession を生成する
        if (player == runner.LocalPlayer && playerSessionPrefab.IsValid)
        {
            runner.Spawn(playerSessionPrefab);
        }

        // テストシーンを直接再生するとき用:参加したらすぐキャラを生成する
        if (spawnPlayerOnJoin && player == runner.LocalPlayer)
        {
            SpawnLocalPlayerForTest(runner, player);
        }
    }

    public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
    {
        Debug.Log($"[Network] PlayerLeft: {player} 人数={PlayerCount}");

        //【追加】相手が抜けたら、部屋を解散する
        if (player != runner.LocalPlayer && State == ConnectionState.Connected)
        {
            LeaveMatch(LeaveReason.OpponentLeft);
        }
    }

    public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason)
    {
        Debug.Log($"[Network] Shutdown: {shutdownReason}");

        //【追加】接続中に失敗した場合は、StartShared の方で「失敗」として扱う
        if (State == ConnectionState.Connecting || State == ConnectionState.Failed)
        {
            return;
        }

        //【追加】自分で抜けたのではないのに切断された → 通信が切れた
        if (!isLeaving && State == ConnectionState.Connected)
        {
            Runner = null; // この Runner はすでに切断されている
            LeaveMatch(LeaveReason.ConnectionLost);
        }
    }

    // テストシーン用のキャラ生成(参加した順番で赤・青を決める)
    private void SpawnLocalPlayerForTest(NetworkRunner runner, PlayerRef player)
    {
        if (playerPrefabs == null || playerPrefabs.Length == 0) return;

        int slot = player.AsIndex % playerPrefabs.Length;
        Vector3 pos;
        if (RespawnManager.Instance != null)
        {
            pos = RespawnManager.Instance.GetRespawnPosition(slot);
        }
        else
        {
            pos = spawnPoints.Length > 0 ? spawnPoints[slot % spawnPoints.Length] : Vector3.up;
        }

        runner.Spawn(playerPrefabs[slot], pos, Quaternion.identity);
        Debug.Log($"[Network] {player} を slot {slot} として生成(テスト用)");
    }

    // ===== 今は使わないコールバック =====
    public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
    public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
    public void OnInput(NetworkRunner runner, NetworkInput input) { }
    public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
    public void OnConnectedToServer(NetworkRunner runner) { }
    public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason) { }
    public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }
    public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason) { }
    //【変更】SimulationMessagePtr は Fusion で「もう使われていない」扱いだが、
    // INetworkRunnerCallbacks に残っているので消せない。警告だけを出さないようにする
#pragma warning disable CS0618
    public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message) { }
#pragma warning restore CS0618
    public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList) { }
    public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }
    public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) { }
    public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ReadOnlySpan<byte> data) { }
    public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }
    public void OnSceneLoadStart(NetworkRunner runner) { }

    //【追加】ネットワークのシーンの読み込みが終わったとき(全員のPCで呼ばれる)
    public void OnSceneLoadDone(NetworkRunner runner)
    {
        Debug.Log($"[Network] シーンの読み込み完了: {SceneManager.GetActiveScene().name}");

        // ゲームシーンなら、自分のキャラを生成する
        PlayerSpawner spawner = FindAnyObjectByType<PlayerSpawner>();
        if (spawner != null)
        {
            spawner.SpawnLocalPlayer(runner);
        }
    }
}
