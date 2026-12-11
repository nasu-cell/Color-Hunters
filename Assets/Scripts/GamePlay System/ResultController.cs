using Fusion;
using UnityEngine;

// ゲームシーンに置く:試合終了後の結果画面での操作
// ・決定ボタンで「待機画面に戻りたい」を送り、自分のキャラ・地雷・弾を片付ける
// ・マスタークライアントは、全員が押したらマッチング待機シーンへ切り替える
// ・テストシーンを直接再生したとき(PlayerSession がないとき)は何もしない
public class ResultController : MonoBehaviour
{
    [SerializeField] private int requiredPlayers = 2;
    [SerializeField] private int matchingSceneBuildIndex = 1; // マッチング待機シーンの Build Profiles 上の番号

    private PlayerInputActions inputActions;
    private bool hasPressed; // 決定ボタンを押したか
    private bool isLoading;  // シーンの切り替えを始めたか

    private void Awake()
    {
        inputActions = new PlayerInputActions();
    }

    private void OnEnable()
    {
        // 結果画面の操作は UI の Map を使う(試合中の GamePlay の操作とは別)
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
        GameManager gameManager = GameManager.Instance;
        if (gameManager == null || gameManager.Object == null || !gameManager.Object.IsValid) return;
        if (gameManager.Phase != GameManager.GamePhase.Finished) return;

        PlayerSession local = PlayerSession.Local;
        if (local == null) return; // テストシーンを直接再生しているとき

        // 決定ボタンで「戻りたい」を送る
        // (メニューが開いているときの決定ボタンは、メニューの操作なので無視する)
        if (!hasPressed && !MenuController.IsOpen && inputActions.UI.Submit.WasPressedThisFrame())
        {
            hasPressed = true;
            local.SetWantsReturn(true);
            DespawnMyObjects();
        }

        // マスタークライアントだけが、全員が押したかを確認してシーンを切り替える
        NetworkManager networkManager = NetworkManager.Instance;
        if (!isLoading && networkManager != null && networkManager.IsMasterClient &&
            PlayerSession.AreAllWantingReturn(requiredPlayers))
        {
            isLoading = true;
            networkManager.LoadNetworkScene(matchingSceneBuildIndex);
        }
    }

    // 自分が持ち主のネットワーク上のオブジェクト(キャラ・地雷・弾)を片付ける
    // Despawn できるのは持ち主だけなので、それぞれのPCが自分の分を片付ける
    private void DespawnMyObjects()
    {
        NetworkManager networkManager = NetworkManager.Instance;
        if (networkManager == null || networkManager.Runner == null) return;
        NetworkRunner runner = networkManager.Runner;

        //【変更】FindObjectsByType(FindObjectsSortMode.None) → FindObjectsByType()(並び順は使っていないので結果は同じ)
        foreach (PlayerController player in FindObjectsByType<PlayerController>())
        {
            DespawnIfMine(runner, player);
        }
        foreach (PaintMine mine in FindObjectsByType<PaintMine>())
        {
            DespawnIfMine(runner, mine);
        }
        foreach (EnergyBullet bullet in FindObjectsByType<EnergyBullet>())
        {
            DespawnIfMine(runner, bullet);
        }

        Debug.Log("[Result] 自分のキャラ・地雷・弾を片付けました");
    }

    private void DespawnIfMine(NetworkRunner runner, NetworkBehaviour behaviour)
    {
        if (behaviour.Object != null && behaviour.Object.IsValid && behaviour.HasStateAuthority)
        {
            runner.Despawn(behaviour.Object);
        }
    }
}
