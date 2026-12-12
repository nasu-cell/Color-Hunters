using System.Collections.Generic;
using Fusion;
using UnityEngine;

// アイテムの出現を管理する(ゲームシーンに1つ置く。NetworkObject を付け、Is Master Client Object にチェック)
// ・試合中だけ、一定時間ごとに、空いている出現地点にアイテムを生成する
// ・試合が終わったら、残っているアイテムを片付ける
// ・この処理はマスタークライアント(StateAuthority)だけが行う
public class ItemManager : NetworkBehaviour
{
    //【追加】出現するアイテムと、その出やすさ(重み)
    // 重みは「ほかのアイテムと比べた出やすさ」。合計が100でなくてもよい
    // 例:ダッシュ 2、塗り範囲 2、衝撃波 1 → ダッシュ 40%、塗り範囲 40%、衝撃波 20%
    [System.Serializable]
    private class ItemEntry
    {
        public NetworkPrefabRef prefab;
        [Min(0f)] public float weight = 1f; // 0 にすると出なくなる
    }

    [SerializeField] private ItemEntry[] itemTable;            //【追加】出現するアイテムと出やすさ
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

        //【変更】出やすさ(重み)に合わせて種類を選ぶ
        if (!TryPickPrefab(out NetworkPrefabRef prefab)) return;

        Transform spawnPoint = freePoints[Random.Range(0, freePoints.Count)];
        Runner.Spawn(prefab, spawnPoint.position, spawnPoint.rotation);
        //NetworkPrefabRef prefab = itemPrefabs[Random.Range(0, itemPrefabs.Length)];
    }

    //【追加】出やすさ(重み)に合わせて、出すアイテムを1つ選ぶ
    // 仕組み:重みの合計の範囲で乱数を1つ引き、それがどのアイテムの区間に入ったかで決める
    //  例:重み 2, 2, 1(合計5)→ 0〜2未満=ダッシュ、2〜4未満=塗り範囲、4〜5未満=衝撃波
    private bool TryPickPrefab(out NetworkPrefabRef prefab)
    {
        prefab = default;

        if (itemTable != null && itemTable.Length > 0)
        {
            float total = 0f;
            foreach (ItemEntry entry in itemTable)
            {
                if (entry != null && entry.prefab.IsValid) total += Mathf.Max(0f, entry.weight);
            }
            if (total <= 0f) return false; // 全部 0 なら何も出さない

            float roll = Random.Range(0f, total);
            foreach (ItemEntry entry in itemTable)
            {
                if (entry == null || !entry.prefab.IsValid) continue;
                float w = Mathf.Max(0f, entry.weight);
                if (w <= 0f) continue;
                if (roll < w)
                {
                    prefab = entry.prefab;
                    return true;
                }
                roll -= w;
            }
            // 計算の誤差で最後まで来たときは、重みのある最後のアイテムにする
            for (int i = itemTable.Length - 1; i >= 0; i--)
            {
                if (itemTable[i] != null && itemTable[i].prefab.IsValid && itemTable[i].weight > 0f)
                {
                    prefab = itemTable[i].prefab;
                    return true;
                }
            }
            return false;
        }

        //【削除】Item Prefabs の欄をなくしたので、Item Table が空なら何も出さない
        return false;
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
