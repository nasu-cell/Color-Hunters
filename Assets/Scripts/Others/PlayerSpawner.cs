using Fusion;
using UnityEngine;

// ゲームシーンに置く:シーンの読み込みが終わったら、自分のキャラを生成する
// ・赤/青は、自分の PlayerSession の Slot で決まる
// ・テストシーンを直接再生したとき(PlayerSession がないとき)は何もしない
//   (その場合はテスト用の NetworkManager が生成する)
public class PlayerSpawner : MonoBehaviour
{
    // プレイヤーPrefab(0番目=赤, 1番目=青)
    [SerializeField] private NetworkPrefabRef[] playerPrefabs;

    private bool hasSpawned;

    // NetworkManager の OnSceneLoadDone から呼ばれる
    public void SpawnLocalPlayer(NetworkRunner runner)
    {
        if (hasSpawned) return;

        PlayerSession session = PlayerSession.Local;
        if (session == null) return;

        hasSpawned = true;

        int slot = session.Slot;
        Vector3 pos = RespawnManager.Instance != null
            ? RespawnManager.Instance.GetRespawnPosition(slot)
            : Vector3.up;

        runner.Spawn(playerPrefabs[slot], pos, Quaternion.identity);
        Debug.Log($"[Spawner] 自分のキャラを生成 ({session.ColorName})");
    }
}
