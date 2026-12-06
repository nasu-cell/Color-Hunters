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

    //【追加】どこからでも参照できるようにする(1つだけ存在する)
    public static NetworkManager Instance { get; private set; }

    [Header("接続設定")]
    [SerializeField] private string defaultSessionName = "ColorHunters_Dev"; // ルーム番号を入れるまでの仮の部屋名
    [SerializeField] private int maxPlayers = 2;                            // 1部屋の最大人数
    [SerializeField] private string titleSceneName = "TitleScene";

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

    //【変更】Sharedモードで部屋に参加する(sessionName を省略すると仮の部屋名を使う)
    public async void StartShared(string sessionName = null)
    {
        if (State == ConnectionState.Connecting || State == ConnectionState.Connected) return;

        State = ConnectionState.Connecting;
        LastError = "";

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

    //【追加】部屋を出てタイトルに戻る
    public async void LeaveToTitle()
    {
        if (Runner != null)
        {
            await Runner.Shutdown();
        }
        Runner = null;
        State = ConnectionState.Disconnected;
        SceneManager.LoadScene(titleSceneName);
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
    }

    public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason)
    {
        Debug.Log($"[Network] Shutdown: {shutdownReason}");
        Runner = null;
        if (State != ConnectionState.Failed)
        {
            State = ConnectionState.Disconnected;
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
    public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message) { }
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
        PlayerSpawner spawner = FindFirstObjectByType<PlayerSpawner>();
        if (spawner != null)
        {
            spawner.SpawnLocalPlayer(runner);
        }
    }
}
