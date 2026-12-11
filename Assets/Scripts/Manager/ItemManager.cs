using System.Collections.Generic;
using Fusion;
using UnityEngine;

// アイテムの出現を管理する(ゲームシーンに1つ置く。NetworkObject を付け、Is Master Client Object にチェック)
// ・試合中だけ、一定時間ごとに、空いている出現地点にアイテムを生成する
// ・試合が終わったら、残っているアイテムを片付ける
// ・この処理はマスタークライアント(StateAuthority)だけが行う
public class ItemManager : NetworkBehaviour
{
    [SerializeField] private NetworkPrefabRef[] itemPrefabs;  // 出現するアイテムの Prefab(この中からランダム)
    [SerializeField] private Transform[] spawnPoints;          // 出現地点
    [SerializeField] private float firstSpawnDelay = 3f;       // 試合開始から最初に出るまでの秒数
    [SerializeField] private float spawnInterval = 10f;        // 出現の間隔(秒)
    [SerializeField] private int maxItems = 3;                 // 同時に出ている最大数

    [Networked] private TickTimer SpawnTimer { get; set; }

    private bool hasCleanedUp; // 試合終了後の片付けを済ませたか

    public override void FixedUpdateNetwork()
    {
        if (!HasStateAuthority) return;

        GameManager gameManager = GameManager.Instance;
        if (gameManager == null) return;

        // 試合が終わったら、残っているアイテムを片付ける(1回だけ)
        if (gameManager.Phase == GameManager.GamePhase.Finished)
        {
            if (!hasCleanedUp)
            {
                hasCleanedUp = true;
                DespawnAllItems();
            }
            return;
        }

        if (!gameManager.IsPlaying)
        {
            SpawnTimer = TickTimer.None;
            return;
        }

        // 試合が始まったら、最初の出現までのタイマーを開始する
        if (!SpawnTimer.IsRunning)
        {
            SpawnTimer = TickTimer.CreateFromSeconds(Runner, firstSpawnDelay);
            return;
        }

        if (!SpawnTimer.Expired(Runner)) return;

        SpawnTimer = TickTimer.CreateFromSeconds(Runner, spawnInterval);
        TrySpawnItem();
    }

    private void TrySpawnItem()
    {
        if (itemPrefabs == null || itemPrefabs.Length == 0) return;
        if (spawnPoints == null || spawnPoints.Length == 0) return;

        ItemObject[] items = FindObjectsByType<ItemObject>();
        if (items.Length >= maxItems) return;

        // アイテムが置かれていない出現地点を集める
        var freePoints = new List<Transform>();
        foreach (Transform point in spawnPoints)
        {
            bool used = false;
            foreach (ItemObject item in items)
            {
                if ((item.transform.position - point.position).sqrMagnitude < 1f)
                {
                    used = true;
                    break;
                }
            }
            if (!used) freePoints.Add(point);
        }
        if (freePoints.Count == 0) return;

        Transform spawnPoint = freePoints[Random.Range(0, freePoints.Count)];
        NetworkPrefabRef prefab = itemPrefabs[Random.Range(0, itemPrefabs.Length)];
        Runner.Spawn(prefab, spawnPoint.position, spawnPoint.rotation);
    }

    private void DespawnAllItems()
    {
        foreach (ItemObject item in FindObjectsByType<ItemObject>())
        {
            if (item.Object != null && item.Object.IsValid && item.HasStateAuthority)
            {
                Runner.Despawn(item.Object);
            }
        }
    }
}
