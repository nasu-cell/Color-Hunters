using Fusion;
using UnityEngine;

// 【新規】キャラの SE を鳴らす(赤と青のキャラの Prefab に付ける)
//
// オンラインで「両方の画面で鳴らす」ための仕組み:
//  ・出来事ごとに「回数」を [Networked] で持つ(ジャンプした回数、パンチした回数 …)
//  ・キャラの持ち主(StateAuthority)が出来事を起こしたら、Notify〜 を呼んで回数を1増やす
//  ・回数が変わると、相手の画面で OnChangedRender が呼ばれて、SE が鳴る
//  ・自分の画面では、Notify〜 の中ですぐに鳴らす(通信を待たないので遅れない)
//
// 回数にしているのは、「同じ出来事が2回続いた」ことも伝わるようにするため
// (true / false だと、true のまま変わらなければ2回目が伝わらない)
public class PlayerSound : NetworkBehaviour
{
    // 自分が操作しているキャラの PlayerSound(地雷など、キャラ以外から鳴らすときに使う)
    public static PlayerSound Local { get; private set; }

    [Header("SE")]
    [SerializeField] private AudioClip jumpSE;          // ジャンプ
    [SerializeField] private AudioClip itemSE;          // アイテム取得
    [SerializeField] private AudioClip punchSE;         // パンチ
    [SerializeField] private AudioClip shotSE;          // エネルギー弾の発射
    [SerializeField] private AudioClip fallSE;          // 落下
    [SerializeField] private AudioClip knockOutSE;      // 撃墜(HPが0になった)
    [SerializeField] private AudioClip mineExplosionSE; // 地雷の爆発
    [SerializeField] private AudioClip shockwaveSE;     // 衝撃波

    [Header("音量")]
    [SerializeField, Range(0f, 1f)] private float remoteVolume = 0.8f; // 相手のキャラの音の大きさ(自分の音を聞き分けやすくする)

    // 出来事ごとの回数(変わったら OnChangedRender で指定した関数が全員の画面で呼ばれる)
    [Networked, OnChangedRender(nameof(OnJumpChanged))] private int JumpCount { get; set; }
    [Networked, OnChangedRender(nameof(OnItemChanged))] private int ItemCount { get; set; }
    [Networked, OnChangedRender(nameof(OnPunchChanged))] private int PunchCount { get; set; }
    [Networked, OnChangedRender(nameof(OnShotChanged))] private int ShotCount { get; set; }
    [Networked, OnChangedRender(nameof(OnFallChanged))] private int FallCount { get; set; }
    [Networked, OnChangedRender(nameof(OnKnockOutChanged))] private int KnockOutCount { get; set; }
    [Networked, OnChangedRender(nameof(OnMineExplosionChanged))] private int MineExplosionCount { get; set; }
    [Networked, OnChangedRender(nameof(OnShockwaveChanged))] private int ShockwaveCount { get; set; }

    public override void Spawned()
    {
        if (HasStateAuthority) Local = this;
    }

    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        if (Local == this) Local = null;
    }

    // ===== 持ち主(StateAuthority)が呼ぶ:回数を増やして、自分の画面ではすぐに鳴らす =====

    public void NotifyJump() { if (!CanNotify()) return; JumpCount++; Play(jumpSE); }
    public void NotifyItem() { if (!CanNotify()) return; ItemCount++; Play(itemSE); }
    public void NotifyPunch() { if (!CanNotify()) return; PunchCount++; Play(punchSE); }
    public void NotifyShot() { if (!CanNotify()) return; ShotCount++; Play(shotSE); }
    public void NotifyFall() { if (!CanNotify()) return; FallCount++; Play(fallSE); }
    public void NotifyKnockOut() { if (!CanNotify()) return; KnockOutCount++; Play(knockOutSE); }
    public void NotifyMineExplosion() { if (!CanNotify()) return; MineExplosionCount++; Play(mineExplosionSE); }
    public void NotifyShockwave() { if (!CanNotify()) return; ShockwaveCount++; Play(shockwaveSE); }

    private bool CanNotify()
    {
        return Object != null && Object.IsValid && HasStateAuthority;
    }

    // ===== 相手の画面:回数が変わったら鳴らす =====
    // (自分の画面では Notify〜 ですでに鳴らしているので、二重に鳴らさない)

    private void OnJumpChanged() => PlayRemote(jumpSE);
    private void OnItemChanged() => PlayRemote(itemSE);
    private void OnPunchChanged() => PlayRemote(punchSE);
    private void OnShotChanged() => PlayRemote(shotSE);
    private void OnFallChanged() => PlayRemote(fallSE);
    private void OnKnockOutChanged() => PlayRemote(knockOutSE);
    private void OnMineExplosionChanged() => PlayRemote(mineExplosionSE);
    private void OnShockwaveChanged() => PlayRemote(shockwaveSE);

    private void PlayRemote(AudioClip clip)
    {
        if (HasStateAuthority) return;
        AudioManager.Instance?.PlaySE(clip, remoteVolume);
    }

    private void Play(AudioClip clip)
    {
        AudioManager.Instance?.PlaySE(clip);
    }
}
