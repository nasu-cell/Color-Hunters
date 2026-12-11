using UnityEngine;
using Fusion;   //【追加】
using System;   //【追加】Action を使うため

public class PlayerStatus : NetworkBehaviour //【変更】MonoBehaviour → NetworkBehaviour
{
    [Header("基本情報")]
    [SerializeField] private int playerId;
    [SerializeField] private Color playerColor;

    [Header("能力値")]
    [SerializeField] private Vector3 paintRange;
    [SerializeField] private float walkSpeed;
    [SerializeField] private float dashSpeed;
    [SerializeField] private float attackPower;
    [SerializeField] private float knockbackPower;
    [SerializeField] private float knockbackUpPower;
    [SerializeField] private float knockbackMultiplier;

    [Header("HP・スタミナ")]
    [SerializeField] private float maxHP;
    //【削除】currentHP は下の [Networked] プロパティ CurrentHP に置き換え
    //[SerializeField] private float currentHP;
    [SerializeField] private float maxStamina;
    [SerializeField] private float staminaConsumption;
    [SerializeField] private float staminaRecovery;
    [SerializeField] private float stamina; // スタミナの計算は自分のPCで行う(相手には下の SyncedStamina で届ける)

    [Header("アイテム能力向上")]
    [SerializeField] private bool isPaintRangeExpanded;
    [SerializeField] private bool isDashUnlimited;

    //【追加】ネットワークで同期するHP
    // ・[Networked] を付けたプロパティは、StateAuthority(このキャラを操作しているPC)が書き込んだ値が全員に配られる
    // ・あとから参加した人にも、その時点の値が届く
    // ・OnChangedRender: 値が変わったとき、全員の画面で指定した関数が呼ばれる
    [Networked, OnChangedRender(nameof(OnCurrentHPChanged))]
    public float CurrentHP { get; set; }

    //【追加】相手の画面にもスタミナを表示するために届ける値
    // 計算は今までどおり自分のPCの stamina で行い、その結果をここに書き写す
    [Networked] private float SyncedStamina { get; set; }

    //【追加】HPが変わったことを外部(将来のHPバーなど)に知らせるイベント(現在HP, 最大HP)
    public event Action<float, float> HPChanged;

    public int PlayerId => playerId;
    public Color PlayerColor => playerColor;
    public Vector3 PaintRange => paintRange;
    public float WalkSpeed => walkSpeed;
    public float DashSpeed => dashSpeed;
    public float AttackPower => attackPower;
    public float KnockbackPower => knockbackPower;
    public float KnockbackUpPower => knockbackUpPower;
    public float KnockbackMultiplier => knockbackMultiplier;
    //【削除】CurrentHP は上の [Networked] プロパティになった
    //public float CurrentHP => currentHP;
    public float MaxHP => maxHP;
    //【変更】相手のキャラなら、届いた値(SyncedStamina)を返す
    public float Stamina => (Object != null && Object.IsValid && !HasStateAuthority) ? SyncedStamina : stamina;
    public float MaxStamina => maxStamina;
    public bool IsPaintRangeExpanded => isPaintRangeExpanded;
    public bool IsDashUnlimited => isDashUnlimited;

    private void Awake()
    {
        stamina = maxStamina;
        //【削除】[Networked] の値は Awake の時点ではまだ使えないので、Spawned で初期化する
        //currentHP = maxHP;
    }

    //【追加】ネットワークに生成されたときに呼ばれる
    public override void Spawned()
    {
        // HPを書き込めるのは StateAuthority だけ
        if (HasStateAuthority)
        {
            CurrentHP = maxHP;
            SyncedStamina = stamina; //【追加】
        }
    }

    //HP変化処理
    // ※これらは StateAuthority(このキャラを操作しているPC)で呼ぶこと
    //   (他人のキャラへのダメージは RPC_ReceiveHit 経由でその持ち主のPCで呼ばれる)
    public void Damage(float damage)
    {
        CurrentHP = Mathf.Max(CurrentHP - damage, 0f); //【変更】currentHP → CurrentHP
    }
    public void Recover(float heart)
    {
        CurrentHP = Mathf.Min(CurrentHP + heart, maxHP); //【変更】
    }
    public void ResetHP()
    {
        CurrentHP = maxHP; //【変更】
    }

    //【追加】CurrentHP が変わったときに全員の画面で呼ばれる
    private void OnCurrentHPChanged()
    {
        Debug.Log($"[HP] {name} HP = {CurrentHP} / {maxHP}");
        HPChanged?.Invoke(CurrentHP, maxHP);
    }

    //スタミナ消費処理
    public void ConsumeStamina(float deltaTime)
    {
        stamina -= staminaConsumption * deltaTime;
        stamina = Mathf.Max(stamina, 0f);
        if (HasStateAuthority) SyncedStamina = stamina; //【追加】相手に届ける
    }

    public void RecoverStamina(float deltaTime)
    {
        stamina += staminaRecovery * deltaTime;
        stamina = Mathf.Min(stamina, maxStamina);
        if (HasStateAuthority) SyncedStamina = stamina; //【追加】相手に届ける
    }
    //アイテム取得時処理
    public void SetDashUnlimited(bool value)
    {
        isDashUnlimited = value;
    }

    public void SetPaintRangeExpanded(bool value)
    {
        isPaintRangeExpanded = value;
    }
}
