using UnityEngine;
using System.Collections.Generic;
using Fusion; //【追加】

// 全タイルの持ち主を管理する(シーンに1つ置く。NetworkObject を付けること)
// シーンに置いた NetworkObject の持ち主(StateAuthority)はマスタークライアントになる
public class TileManager : NetworkBehaviour //【変更】MonoBehaviour → NetworkBehaviour
{
    //【追加】同期できるタイルの最大数(足りなくなったら増やす)
    public const int MaxTiles = 512;

    //【追加】どこからでも参照できるようにする
    public static TileManager Instance { get; private set; }

    // 要素の順番がそのまま「タイルの番号」になる(全員のPCで同じ順番になる)
    [SerializeField] private List<Tile> tiles = new List<Tile>();

    //【追加】プレイヤーIDごとの色(0=赤, 1=青)
    [SerializeField] private Color[] playerColors = { Color.red, Color.blue };

    //【追加】全タイルの持ち主の一覧(0=なし, 1=プレイヤーID0, 2=プレイヤーID1 ...)
    // [Networked] の配列は NetworkArray を使い、Capacity で最大の長さを決める
    [Networked, Capacity(MaxTiles)] private NetworkArray<byte> Owners => default;

    private readonly Dictionary<Tile, int> tileIndex = new Dictionary<Tile, int>();
    private ChangeDetector changeDetector;

    private void Awake()
    {
        Instance = this;

        // タイル → 番号 の対応表を作る
        for (int i = 0; i < tiles.Count; i++)
        {
            tileIndex[tiles[i]] = i;
        }
        if (tiles.Count > MaxTiles)
        {
            Debug.LogError($"[Tile] タイルが多すぎます({tiles.Count}枚)。MaxTiles を増やしてください");
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public override void Spawned()
    {
        // [Networked] の値が変わったかを Render で調べるための仕組み
        changeDetector = GetChangeDetector(ChangeDetector.Source.SimulationState);

        // あとから参加した人も、今の塗られ方を表示する
        ApplyAllTiles();
    }

    // 毎フレーム、全員の画面で呼ばれる
    public override void Render()
    {
        foreach (string change in changeDetector.DetectChanges(this))
        {
            if (change == nameof(Owners))
            {
                ApplyAllTiles();
                break;
            }
        }
    }

    //【追加】タイルを塗りたいときに呼ぶ(どのPCからでも呼べる)
    // 自分がマスタークライアントなら直接塗り、そうでなければマスタークライアントに依頼する
    public void RequestPaint(Vector3 center, Vector3 halfExtents, int playerId)
    {
        if (Object == null || !Object.IsValid) return;

        if (HasStateAuthority)
        {
            PaintBox(center, halfExtents, playerId);
        }
        else
        {
            RPC_RequestPaint(center, halfExtents, (byte)playerId);
        }
    }

    // マスタークライアントで実行される
    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    private void RPC_RequestPaint(Vector3 center, Vector3 halfExtents, byte playerId)
    {
        PaintBox(center, halfExtents, playerId);
    }

    // 範囲内のタイルの持ち主を書き換える(マスタークライアントだけが実行する)
    private void PaintBox(Vector3 center, Vector3 halfExtents, int playerId)
    {
        byte value = (byte)(playerId + 1);
        Collider[] hits = Physics.OverlapBox(center, halfExtents);

        foreach (Collider hit in hits)
        {
            Tile tile = hit.GetComponent<Tile>();
            if (tile == null) continue;
            if (!tileIndex.TryGetValue(tile, out int index)) continue;

            if (Owners[index] != value)
            {
                Owners.Set(index, value);
            }
        }
    }

    // 持ち主の一覧どおりに、全タイルの見た目を更新する(全員の画面で実行される)
    private void ApplyAllTiles()
    {
        for (int i = 0; i < tiles.Count && i < MaxTiles; i++)
        {
            int ownerId = Owners[i] - 1;
            if (ownerId < 0) continue;
            if (tiles[i].OwnerId == ownerId) continue; // すでにその色なら何もしない

            tiles[i].Paint(ownerId, GetPlayerColor(ownerId));
        }
    }

    public Color GetPlayerColor(int playerId)
    {
        if (playerId >= 0 && playerId < playerColors.Length)
        {
            return playerColors[playerId];
        }
        return Color.white;
    }

#if UNITY_EDITOR
    //【追加】ステージ作り用:シーンにあるタイルを全部集めて、tiles の一覧を作り直す
    // TileManager の右上の「⋮」→「シーンのタイルを集める」で実行する(エディタで使うだけ)
    // ・タイルを置いた・消したあとは、必ず実行する
    // ・位置の順(奥行き Z → 横 X → 高さ Y)に並べるので、毎回同じ順番になる
    // ・一覧はシーンに保存されるので、全員のPCで同じ番号になる
    [ContextMenu("シーンのタイルを集める")]
    private void CollectTilesInScene()
    {
        Tile[] found = FindObjectsByType<Tile>(FindObjectsInactive.Include);

        var list = new List<Tile>(found);
        list.Sort((a, b) =>
        {
            Vector3 pa = a.transform.position;
            Vector3 pb = b.transform.position;
            int c = Mathf.RoundToInt(pa.z * 100).CompareTo(Mathf.RoundToInt(pb.z * 100));
            if (c != 0) return c;
            c = Mathf.RoundToInt(pa.x * 100).CompareTo(Mathf.RoundToInt(pb.x * 100));
            if (c != 0) return c;
            return Mathf.RoundToInt(pa.y * 100).CompareTo(Mathf.RoundToInt(pb.y * 100));
        });

        UnityEditor.Undo.RecordObject(this, "シーンのタイルを集める");
        tiles = list;
        UnityEditor.EditorUtility.SetDirty(this); // 変更をシーンに保存させる

        if (tiles.Count > MaxTiles)
        {
            Debug.LogError($"[Tile] タイルが {tiles.Count} 枚あります。MaxTiles({MaxTiles})を超えているので、増やしてください");
        }
        else
        {
            Debug.Log($"[Tile] タイルを {tiles.Count} 枚集めました(上限 {MaxTiles} 枚)");
        }
    }
#endif

    //【変更】数えるときは、全員で共通の「持ち主の一覧」を使う
    public int GetOwnedTileCount(int playerId)
    {
        if (Object == null || !Object.IsValid) return 0;

        byte value = (byte)(playerId + 1);
        int count = 0;
        for (int i = 0; i < tiles.Count && i < MaxTiles; i++)
        {
            if (Owners[i] == value)
            {
                count++;
            }
        }
        return count;
        //int count = 0;
        //foreach(Tile tile in tiles)
        //{
        //    if(tile.OwnerId == playerId)
        //    {
        //        count++;
        //    }
        //}
        //return count;
    }
}
