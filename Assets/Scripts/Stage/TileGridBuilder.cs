using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

// 【新規】ステージ作り用:タイルの Prefab を格子状に並べる(エディタで使うだけ。ゲーム中は何もしない)
// 使い方:
//  1. 空の GameObject に付ける(この GameObject の位置が、並べたタイルの中心になる)
//  2. Tile Prefab・列数・行数を設定する
//  3. コンポーネントの右上の「⋮」→「タイルを並べる」
//  4. 穴を空けたい場所のタイルは、手で削除してよい
//  5. 最後に TileManager の「⋮」→「シーンのタイルを集める」を必ず実行する
public class TileGridBuilder : MonoBehaviour
{
    [SerializeField] private GameObject tilePrefab;
    [SerializeField] private int columns = 20;      // 横(X方向)の枚数
    [SerializeField] private int rows = 20;         // 縦(Z方向)の枚数
    [SerializeField] private float spacing = 2f;    // タイルの間隔(タイルの Scale が 2 なら 2)

#if UNITY_EDITOR
    [ContextMenu("タイルを並べる")]
    private void BuildGrid()
    {
        if (tilePrefab == null)
        {
            Debug.LogError("[TileGrid] Tile Prefab を設定してください");
            return;
        }

        // 前に並べたタイル(この GameObject の子)を消す
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Undo.DestroyObjectImmediate(transform.GetChild(i).gameObject);
        }

        // 中心がこの GameObject の位置になるように、端の位置を計算する
        float startX = -(columns - 1) * spacing / 2f;
        float startZ = -(rows - 1) * spacing / 2f;

        for (int z = 0; z < rows; z++)
        {
            for (int x = 0; x < columns; x++)
            {
                // PrefabUtility を使うと、Prefab とのつながりを保ったまま置ける
                GameObject tile = (GameObject)PrefabUtility.InstantiatePrefab(tilePrefab, transform);
                tile.transform.localPosition = new Vector3(startX + x * spacing, 0f, startZ + z * spacing);
                tile.name = $"Tile_{x}_{z}";
                Undo.RegisterCreatedObjectUndo(tile, "タイルを並べる");
            }
        }

        Debug.Log($"[TileGrid] {columns * rows} 枚のタイルを並べました。TileManager の「シーンのタイルを集める」を実行してください");
    }
#endif
}
