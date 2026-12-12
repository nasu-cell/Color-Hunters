using UnityEngine;
using Fusion; //【追加】
using static PlayerController;
public class PaintMine : NetworkBehaviour //【変更】MonoBehaviour → NetworkBehaviour
{
    [SerializeField] private Collider hitPoint;
    [SerializeField] private float damage;
    [SerializeField] private float knockbackPower;
    [SerializeField] private float knockbackUpPower;
    [SerializeField] private Vector3 center;
    [SerializeField] private Vector3 halfExtents;

    //【変更】踏んだ人のPCで「自分の地雷か」を判定するので、持ち主のIDは [Networked] にする
    [Networked] private int OwnerId { get; set; }

    // 以下は地雷を置いた人のPCでだけ使う値なので同期しない
    private Color ownerColor;
    private PlayerMineController ownerMineController;

    private bool isTriggered;  //【追加】踏んだ人のPCで、二重に爆発させないためのフラグ
    private bool isDespawning; //【追加】持ち主のPCで、二重に消さないためのフラグ

    // 地雷を置いた人のPCで、Spawn の直前に呼ばれる
    public void Initialize(int id, Color color, PlayerMineController mineController)
    {
        OwnerId = id; //【変更】[Networked] に書き込む
        ownerColor = color;
        ownerMineController = mineController;
    }

    //【追加】ネットワークに生成されたとき、全員の画面で呼ばれる
    public override void Spawned()
    {
        // 置いた人以外の画面では、地雷の見た目を消す(当たり判定は残す)
        if (!HasStateAuthority)
        {
            foreach (Renderer r in GetComponentsInChildren<Renderer>())
            {
                r.enabled = false;
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (Object == null || isTriggered) return; //【追加】

        PlayerController targetController = other.GetComponentInParent<PlayerController>();
        PlayerStatus targetStatus = other.GetComponentInParent<PlayerStatus>();

        if (targetController == null || targetStatus == null)
        {
            return;
        }

        //【追加】判定は「踏んだキャラを操作しているPC」だけで行う
        // (相手のキャラのコピーが自分の画面で地雷に触れても、ここで無視する)
        if (!targetController.HasStateAuthority)
        {
            return;
        }

        if (targetStatus.PlayerId == OwnerId) //【変更】ownerId → OwnerId
        {
            return;
        }

        isTriggered = true;

        //【変更】踏んだのは自分のキャラなので、RPCを使わず直接ノックバックとダメージを与える
        if (targetController.CurrentState != PlayerState.Respawning)
        {
            targetController.StartKnockback(transform.position, knockbackPower, knockbackUpPower);
            targetStatus.Damage(damage);
        }

        //【変更】地雷を消せるのは持ち主だけなので、持ち主のPCに依頼する
        RPC_Explode();
        //PaintTiles(center, halfExtents);
        //ownerMineController.RemoveMine(this);
        //Destroy(gameObject);
    }

    //【追加】地雷の持ち主(StateAuthority)のPCで実行される
    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    private void RPC_Explode()
    {
        if (isDespawning) return;
        isDespawning = true;

        Debug.Log($"[Mine] 地雷が爆発 owner={OwnerId}");

        PaintTiles(center, halfExtents);

        ownerMineController.RemoveMine(this);
        PlayerSound.Local?.NotifyMineExplosion(); //【追加】SE(地雷の持ち主のキャラから両方の画面に鳴らす)
        Runner.Despawn(Object); // 全員の画面から消える
    }

    public void PaintTiles(Vector3 center, Vector3 halfExtents)
    {
        //【変更】直接塗るのではなく TileManager に依頼する(全員の画面に反映される)
        if (TileManager.Instance != null)
        {
            TileManager.Instance.RequestPaint(transform.position + center, halfExtents, OwnerId);
        }
        //Collider[] hits = Physics.OverlapBox(transform.position + center, halfExtents);
        //foreach (Collider hit in hits)
        //{
        //    Tile tile = hit.GetComponent<Tile>();
        //    if (tile == null) continue;
        //    tile.Paint(OwnerId, ownerColor);
        //}
    }
}
