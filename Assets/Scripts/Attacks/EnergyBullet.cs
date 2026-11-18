using UnityEngine;
using Fusion; //【追加】
using static PlayerController;

public class EnergyBullet : NetworkBehaviour //【変更】MonoBehaviour → NetworkBehaviour
{
    [SerializeField] private float moveSpeed;
    [SerializeField] private float lifeTime;
    [SerializeField] private float minDamage;
    [SerializeField] private float maxDamage;
    [SerializeField] private float minKnockbackPower;
    [SerializeField] private float maxKnockbackPower;
    [SerializeField] private float minKnockbackUpPower;
    [SerializeField] private float maxKnockbackUpPower;
    [SerializeField] private float minSize;
    [SerializeField] private float maxSize;

    //【変更】相手の画面でも必要な値は [Networked] にする
    // ・ChargeRate : 弾の大きさを決めるので、相手の画面でも必要
    // ・OwnerId    : 誰の弾かの判定に使う
    // ・LifeTimer  : 寿命のタイマー(Fusionのtickで数える)
    [Networked] private float ChargeRate { get; set; }
    [Networked] private int OwnerId { get; set; }
    [Networked] private TickTimer LifeTimer { get; set; }

    private Vector3 moveDirection;
    private float damage;
    private float knockbackPower;
    private float knockbackUpPower;
    private bool isDespawning; //【追加】二重に消そうとしないためのフラグ

    //【削除】寿命は Destroy ではなく TickTimer で管理する
    //void Start()
    //{
    //    Destroy(gameObject, lifeTime);
    //}

    //【削除】移動は Update ではなく FixedUpdateNetwork で行う
    //void Update()
    //{
    //    transform.position += moveDirection * moveSpeed * Time.deltaTime;
    //}

    // 弾を撃った人のPCで、Spawn の直前(Spawned より前)に呼ばれる
    public void Initialize(float rate, int id, Vector3 direction)
    {
        ChargeRate = rate; //【変更】[Networked] に書き込む
        OwnerId = id;      //【変更】
        moveDirection = direction.normalized;
    }

    //【追加】ネットワークに生成されたとき、全員の画面で呼ばれる
    public override void Spawned()
    {
        // ChargeRate は相手の画面にも届いているので、全員が同じ大きさ・威力を計算できる
        float size = Mathf.Lerp(minSize, maxSize, ChargeRate);
        damage = Mathf.Lerp(minDamage, maxDamage, ChargeRate);
        knockbackPower = Mathf.Lerp(minKnockbackPower, maxKnockbackPower, ChargeRate);
        knockbackUpPower = Mathf.Lerp(minKnockbackUpPower, maxKnockbackUpPower, ChargeRate);
        transform.localScale = Vector3.one * size;

        if (HasStateAuthority)
        {
            // lifeTime 秒後に期限切れになるタイマー
            LifeTimer = TickTimer.CreateFromSeconds(Runner, lifeTime);
        }
    }

    //【追加】弾を動かすのは撃った人のPC(StateAuthority)だけ
    // 位置は NetworkTransform が相手の画面に同期する
    public override void FixedUpdateNetwork()
    {
        if (!HasStateAuthority) return;

        transform.position += moveDirection * moveSpeed * Runner.DeltaTime;

        if (LifeTimer.Expired(Runner))
        {
            DespawnSelf();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        //【追加】当たり判定は撃った人のPCだけで行う
        // (相手の画面にある弾のコピーでも OnTriggerEnter は呼ばれるので、ここで止める)
        if (Object == null || !HasStateAuthority || isDespawning) return;

        PlayerController targetController = other.GetComponentInParent<PlayerController>();
        PlayerStatus targetStatus = other.GetComponentInParent<PlayerStatus>();

        if (targetController == null || targetStatus == null)
        {
            DespawnSelf(); //【変更】Destroy → DespawnSelf
            return;
        }
        if (targetStatus.PlayerId == OwnerId)
        {
            return;
        }
        if (targetController.CurrentState != PlayerState.Respawning)
        {
            //【変更】相手のPCにRPCで依頼する
            targetController.RPC_ReceiveHit(transform.position, knockbackPower, knockbackUpPower, damage);
            //targetController.StartKnockback(transform.position, knockbackPower, knockbackUpPower);
            //targetStatus.Damage(damage);
        }

        DespawnSelf(); //【変更】Destroy → DespawnSelf
    }

    //【追加】ネットワーク上から弾を消す(全員の画面から消える)
    private void DespawnSelf()
    {
        if (isDespawning) return;
        isDespawning = true;
        Runner.Despawn(Object);
    }
}
