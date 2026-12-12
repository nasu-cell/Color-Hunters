using UnityEngine;
using Cysharp.Threading.Tasks;
using System;
using System.Threading;
using System.Collections.Generic;
using Fusion; //【変更】Fusionを使う
public class PlayerController : NetworkBehaviour //【変更】MonoBehaviour → NetworkBehaviour
{
    //プレイヤーの状態
    public enum PlayerState
    {
        Normal,
        Attacking,
        Knockback,
        Respawning
    }
    [Header("アクション関連")]
    [SerializeField] private bool isDashing; //ダッシュしているか
    [SerializeField] private bool isDashPressed; //ダッシュボタンを押しているかどうか
    [SerializeField] private bool canDash; //ダッシュできるか
    [SerializeField] private float gravity; //重力加速度
    [SerializeField] private float jumpPower; //ジャンプ力
    [SerializeField] private float rotationSpeed; //視点回転速度
    [SerializeField] private Transform attackPoint; //攻撃発生ポイント
    [SerializeField] private Vector3 attackRange; //攻撃範囲
    [SerializeField] private float attackDuration; //攻撃持続時間
    [SerializeField] private float attackRecoveryTime; //攻撃の後隙
    [SerializeField] private GameObject energyBulletPrefab; //射撃攻撃プレハブ
    [SerializeField] private Transform shotPoint; //発射位置
    [SerializeField] private float maxChargeTime; //最大チャージ時間
    [SerializeField] private float chargeTime; //チャージ時間
    [SerializeField] private bool isCharging; //チャージしているかどうか
    [SerializeField] private float shotRecoveryTime; //チャージショットの最大後隙
    [SerializeField] private GameObject minePrefab; //地雷プレハブ
    [SerializeField] private Transform minePoint; //地雷設置位置
    [SerializeField] private GameObject shockwaveItem; //衝撃波アイテム

    //【変更】状態を [Networked] にして相手の画面にも届くようにする
    // (相手がリスポーン中かどうかなどを、攻撃する側の画面でも判定できるようになる)
    // ※[Header] はプロパティには付けられないので、次の行の変数に移動
    [Networked] private PlayerState currentState { get; set; } //プレイヤーの現在の状態
    //【追加】リスポーンしてから動けるようになるまでのタイマー
    [Networked] private TickTimer RespawnTimer { get; set; }
    [Header("内部情報")]
    private float moveSpeed;　//移動速度
    private Vector3 moveDirection;　//移動方向
    private float verticalVelocity; //上下速度の速度
    private Vector3 knockbackVelocity; //ノックバック時の速度

    [Header("他クラス参照")]
    private PlayerAnimationController animationController; //アニメーションコントローラ
    private CharacterController characterController; //キャラクターコントローラ
    private PlayerStatus playerStatus; //プレイヤーステータス
    private PlayerMineController mineController; //地雷の設置状況
    private PlayerInventory playerInventory;
    private NetworkTransform networkTransform; //【追加】ワープ(Teleport)に使う
    private PlayerSound playerSound; //【追加】SE を鳴らす(両方の画面で鳴る)
    private HashSet<PlayerController> hitPlayersController = new HashSet<PlayerController>();
    private HashSet<PlayerStatus> hitPlayersStatus = new HashSet<PlayerStatus>();
    private CancellationTokenSource attackCancellation;

    [Header("外部から参照するもの")]
    public PlayerState CurrentState => currentState;
    //【変更】相手のキャラでも「ダッシュ中か」がわかるように、[Networked] の値を返す
    // (相手のキャラでは PlayerController が止まっているため、isDashing は更新されない)
    public bool IsDashing => (Object != null && Object.IsValid) ? (bool)IsDashingNet : isDashing;

    //【追加】ダッシュ中かどうかを相手に届ける(ダッシュのエフェクトを相手の画面でも出すため)
    [Networked] private NetworkBool IsDashingNet { get; set; }
    void Awake()
    {
        animationController = GetComponent<PlayerAnimationController>();
        characterController = GetComponent<CharacterController>();
        playerStatus = GetComponent<PlayerStatus>();
        mineController = GetComponent<PlayerMineController>();
        playerInventory = GetComponent<PlayerInventory>();
        networkTransform = GetComponent<NetworkTransform>(); //【追加】
        playerSound = GetComponent<PlayerSound>(); //【追加】
    }
    //【変更】Update → FixedUpdateNetwork（Fusionのtickごとに呼ばれる）
    // この直後にNetworkTransformが位置を記録するので、移動後の位置が確実に相手へ送られる
    public override void FixedUpdateNetwork()
    {
        //【追加】自分のキャラだけ動かす
        if (!HasStateAuthority) return;

        //【追加】リスポーンの判定と待ち時間の処理(リスポーン中はここで終わる)
        if (UpdateRespawn()) return;

        if (currentState != PlayerState.Respawning)
        {
            // スタミナ管理
            if (isDashPressed)
            {
                if (!playerStatus.IsDashUnlimited)
                {
                    playerStatus.ConsumeStamina(Runner.DeltaTime);
                }
            }
            else
            {
                playerStatus.RecoverStamina(Runner.DeltaTime);
            }

            if (playerStatus.Stamina > 0f)
            {
                canDash = true;
            }
            else
            {
                canDash = false;
            }

            //走れってるか判定
            isDashing = playerStatus.IsDashUnlimited || (canDash && isDashPressed);
            IsDashingNet = isDashing; //【追加】相手に届ける

            Vector3 velocity = Vector3.zero;

            // 重力処理
            if (currentState == PlayerState.Knockback)
            {
                verticalVelocity += gravity * Runner.DeltaTime;
            }
            else if (characterController.isGrounded)
            {
                if (verticalVelocity < 0)
                {
                    verticalVelocity = -2f;
                }
            }
            else
            {
                verticalVelocity += gravity * Runner.DeltaTime;
            }

            moveSpeed = isDashing ? playerStatus.DashSpeed : playerStatus.WalkSpeed;

            // 状態に応じた水平方向の移動
            if (currentState == PlayerState.Normal)
            {
                velocity = moveDirection * moveSpeed;

                float currentSpeed = moveDirection.magnitude * moveSpeed;
                animationController.UpdateMoveSpeed(currentSpeed);
                animationController.UpdateDash(isDashing);

                if (moveDirection != Vector3.zero)
                {
                    Quaternion targetRotation = Quaternion.LookRotation(moveDirection);
                    transform.rotation = Quaternion.Slerp(
                        transform.rotation,
                        targetRotation,
                        rotationSpeed * Runner.DeltaTime
                    );
                }
            }
            else if (currentState == PlayerState.Knockback)
            {
                velocity = knockbackVelocity;
            }

            // 上下方向の速度を加える
            velocity.y = verticalVelocity;

            // 移動
            characterController.Move(velocity * Runner.DeltaTime);

            // ノックバック終了判定
            if (currentState == PlayerState.Knockback &&
                characterController.isGrounded &&
                verticalVelocity <= 0)
            {
                currentState = PlayerState.Normal;
                knockbackVelocity = Vector3.zero;
                verticalVelocity = -2f;
            }

            //チャージ処理
            if (isCharging)
            {
                chargeTime = Mathf.Min(chargeTime + Runner.DeltaTime, maxChargeTime);
            }
        }
    }

    //移動入力の受け取り
    public void SetMoveInput(Vector3 direction, bool dash)
    {
        if (currentState == PlayerState.Respawning)
        {
            moveDirection = Vector3.zero;
            isDashPressed = false;
            return;
        }
        moveDirection = direction;
        isDashPressed = dash;
    }

    //近接攻撃
    public void Attack()
    {
        if (currentState != PlayerState.Normal)
        {
            return;
        }
        currentState = PlayerState.Attacking;
        animationController.PlayAttack();
        playerSound?.NotifyPunch(); //【追加】SE
    }
    public void StartAttackHitbox()
    {
        AttackHitboxAsync().Forget();
    }
    private async UniTask AttackHitboxAsync()
    {
        hitPlayersController.Clear();
        hitPlayersStatus.Clear();
        float elapsedTime = 0f;

        while (elapsedTime < attackDuration)
        {
            CheckAttackHit();

            elapsedTime += Time.deltaTime;
            await UniTask.Yield();
        }
    }
    private void CheckAttackHit()
    {
        float multiplier = playerStatus.KnockbackMultiplier;

        Collider[] hits = Physics.OverlapBox(
            attackPoint.position,
            attackRange / 2f,
            attackPoint.rotation
        );
        foreach (Collider hit in hits)
        {
            PlayerController targetController = hit.GetComponentInParent<PlayerController>();
            PlayerStatus targetStatus = hit.GetComponentInParent<PlayerStatus>();

            if (targetController == null || targetController == this || targetStatus == null)
            {
                continue;
            }

            if (targetController.CurrentState != PlayerState.Respawning)
            {
                if (hitPlayersController.Add(targetController))
                {
                    //【変更】相手のキャラを直接動かすのではなく、
                    // 相手のキャラを管理しているPCに「ノックバックとダメージ」をRPCで依頼する
                    targetController.RPC_ReceiveHit(
                        transform.position,
                        playerStatus.KnockbackPower * multiplier,
                        playerStatus.KnockbackUpPower * multiplier,
                        playerStatus.AttackPower
                    );
                }
                //【削除】ダメージは RPC_ReceiveHit の中で行うので不要
                //if (hitPlayersStatus.Add(targetStatus))
                //{
                //    targetStatus.Damage(playerStatus.AttackPower);
                //}
            }
        }
    }
    public void OnAttackAnimationEnd()
    {
        AttackRecoveryAsync(attackRecoveryTime).Forget();
    }

    //攻撃後の後隙
    private async UniTask AttackRecoveryAsync(float time)
    {
        await UniTask.Delay(TimeSpan.FromSeconds(time));
        if (currentState == PlayerState.Attacking)
        {
            currentState = PlayerState.Normal;
        }
    }
    public void Jump()
    {
        if (currentState != PlayerState.Normal || !characterController.isGrounded)
        {
            return;
        }
        animationController.PlayJump();
        verticalVelocity = jumpPower;
        playerSound?.NotifyJump(); //【追加】SE
    }

    //射撃処理
    public void StartCharging()
    {
        if (currentState == PlayerState.Normal)
        {
            chargeTime = 0f;
            isCharging = true;
        }
    }
    public void ReleaseShot()
    {
        if (!isCharging || currentState == PlayerState.Respawning) return;

        currentState = PlayerState.Attacking;

        isCharging = false;

        float chargeRate = chargeTime / maxChargeTime;
        //【変更】Instantiate → Runner.Spawn(相手の画面にも弾が出る)
        // onBeforeSpawned: 生成の直前に呼ばれる。ここで [Networked] の初期値を書き込むと、
        //                  相手の画面にも「生成と同時に」その値が届く
        Vector3 shotDirection = transform.forward;
        int ownerId = playerStatus.PlayerId;
        Runner.Spawn(
            energyBulletPrefab,
            shotPoint.position,
            Quaternion.LookRotation(shotDirection),
            onBeforeSpawned: (runner, obj) =>
            {
                obj.GetComponent<EnergyBullet>().Initialize(chargeRate, ownerId, shotDirection);
            }
        );
        playerSound?.NotifyShot(); //【追加】SE
        //EnergyBullet energyBullet = Instantiate(energyBulletPrefab, shotPoint.position, Quaternion.LookRotation(transform.forward)).GetComponent<EnergyBullet>();
        //energyBullet.Initialize(chargeRate, playerStatus.PlayerId, transform.forward);

        chargeTime = 0f;
        float time = Mathf.Lerp(0, shotRecoveryTime, chargeRate);
        AttackRecoveryAsync(time).Forget();
    }

    //地雷設置処理
    public void SetMine()
    {
        if (currentState != PlayerState.Normal)
        {
            return;
        }

        //【変更】Instantiate → Runner.Spawn(相手の画面にも地雷が出る)
        NetworkObject mineObject = Runner.Spawn(
            minePrefab,
            minePoint.position,
            minePrefab.transform.rotation,
            onBeforeSpawned: (runner, obj) =>
            {
                obj.GetComponent<PaintMine>().Initialize(playerStatus.PlayerId, playerStatus.PlayerColor, mineController);
            }
        );
        PaintMine mine = mineObject.GetComponent<PaintMine>();
        //PaintMine mine = Instantiate(minePrefab, minePoint.position, minePrefab.transform.rotation).GetComponent<PaintMine>();
        //mine.Initialize(playerStatus.PlayerId, playerStatus.PlayerColor, mineController);

        mineController.AddMine(mine);
    }
    public void UseItem()
    {
        if (currentState != PlayerState.Normal)
        {
            return;
        }
        if (!playerInventory.UseShockwaveItem())
        {
            return;
        }

        playerSound?.NotifyShockwave(); //【追加】SE
        ShockwaveItem item = Instantiate(shockwaveItem, transform.position, shockwaveItem.transform.rotation).GetComponent<ShockwaveItem>();
        item.Initialize(playerStatus.PlayerId, playerStatus.PlayerColor);

        Debug.Log("UseItem");
    }
    public void StartKnockback(Vector3 attackerPosition, float power, float upPower)
    {
        if (currentState == PlayerState.Knockback)
        {
            return;
        }
        if (isCharging)
        {
            isCharging = false;
            chargeTime = 0f;
        }
        currentState = PlayerState.Knockback;

        Vector3 direction = transform.position - attackerPosition;
        direction.y = 0;
        direction.Normalize();

        knockbackVelocity = direction * power;
        verticalVelocity = upPower;
    }
    //【追加】攻撃を受けたときの処理
    // [Rpc] を付けると、別のPCから呼び出せる関数になる
    //  ・RpcSources.All          : 誰が呼んでもよい(攻撃した相手のPCから呼ばれるため)
    //  ・RpcTargets.StateAuthority : このキャラの StateAuthority(操作しているPC)で実行する
    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void RPC_ReceiveHit(Vector3 attackerPosition, float power, float upPower, float damage)
    {
        Debug.Log($"[RPC] {name} が攻撃を受けた damage={damage}");

        if (currentState == PlayerState.Respawning)
        {
            return;
        }
        StartKnockback(attackerPosition, power, upPower);
        playerStatus.Damage(damage);
    }

    //【追加】アイテムを受け取る(マスタークライアントから、このキャラの持ち主のPCに届く)
    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void RPC_ReceiveItem(ItemType itemType)
    {
        Debug.Log($"[Item] {name} が {itemType} を受け取った");
        playerSound?.NotifyItem(); //【追加】SE

        switch (itemType)
        {
            case ItemType.Dash:
                playerInventory.GetDashItem();
                break;
            case ItemType.PaintRange:
                playerInventory.GetPaintItem();
                break;
            case ItemType.Shockwave:
                playerInventory.GetShockwaveItem();
                break;
        }
    }

    //【追加】リスポーンの判定と待ち時間の処理(自分のキャラの FixedUpdateNetwork から呼ばれる)
    // リスポーン中なら true を返す
    private bool UpdateRespawn()
    {
        if (currentState == PlayerState.Respawning)
        {
            // 待ち時間が終わったら動けるようにする
            if (RespawnTimer.Expired(Runner))
            {
                RespawnTimer = TickTimer.None;
                currentState = PlayerState.Normal;
                return false;
            }
            return true;
        }

        RespawnManager respawnManager = RespawnManager.Instance;
        if (respawnManager == null) return false;

        //【変更】HPが0になったときと、落下したときで、鳴らす SE を分ける
        if (playerStatus.CurrentHP <= 0f)
        {
            playerSound?.NotifyKnockOut(); // 撃墜
            StartRespawn();
            return true;
        }
        if (transform.position.y < respawnManager.FallY)
        {
            playerSound?.NotifyFall(); // 落下
            StartRespawn();
            return true;
        }
        //// HPが0になった、または落下した
        //if (playerStatus.CurrentHP <= 0f || transform.position.y < respawnManager.FallY)
        //{
        //    StartRespawn();
        //    return true;
        //}
        return false;
    }

    //【変更】中身を実装:リスポーン地点にワープして、一定時間動けなくする
    // ※自分のキャラ(StateAuthority)でだけ実行する
    public void StartRespawn()
    {
        if (!HasStateAuthority) return;

        RespawnManager respawnManager = RespawnManager.Instance;
        if (respawnManager == null) return;

        // 状態をリスポーン中にする([Networked] なので相手の画面にも伝わり、攻撃が当たらなくなる)
        currentState = PlayerState.Respawning;

        // 動きに関する値をリセット
        isCharging = false;
        chargeTime = 0f;
        moveDirection = Vector3.zero;
        verticalVelocity = 0f;
        knockbackVelocity = Vector3.zero;
        animationController.UpdateMoveSpeed(0f);

        // リスポーン地点にワープ
        // ・CharacterController を有効のまま動かすと元の位置に戻されるので、一度無効にする
        // ・NetworkTransform.Teleport を使うと、相手の画面でも滑らずに一瞬で移動する
        Vector3 respawnPosition = respawnManager.GetRespawnPosition(playerStatus.PlayerId);
        characterController.enabled = false;
        networkTransform.Teleport(respawnPosition);
        characterController.enabled = true;

        // HPを全回復
        playerStatus.ResetHP();

        // 一定時間後に動けるようにする
        RespawnTimer = TickTimer.CreateFromSeconds(Runner, respawnManager.RespawnDelay);

        Debug.Log($"[Respawn] {name} リスポーン開始 {respawnManager.RespawnDelay}秒後に復帰");
    }
}
