using UnityEngine;
using Fusion; //【追加】

//【変更】MonoBehaviour → NetworkBehaviour
// アイテムの残り時間と衝撃波の数を [Networked] にして、相手の画面にも表示できるようにする
// ・書き込むのは、このキャラを操作しているPC(StateAuthority)だけ
//   (アイテムは RPC_ReceiveItem で、衝撃波の使用は自分の操作で、どちらも StateAuthority 側で呼ばれる)
public class PlayerInventory : NetworkBehaviour
{
    [SerializeField] private PlayerStatus playerStatus;
    [SerializeField] private float itemDuration;
    [SerializeField] private int maxShockwaveCount;

    //【変更】残り時間を float で減らしていく代わりに、TickTimer で管理する
    // TickTimer は「何tick目に終わるか」を持つだけなので、相手の画面でも残り時間を計算できる
    [Networked] private TickTimer DashTimer { get; set; }
    [Networked] private TickTimer PaintTimer { get; set; }
    [Networked] private int shockwaveCount { get; set; }
    //【削除】
    //private float dashItemTime;
    //private float paintItemTime;
    //private int shockwaveCount;

    // [Networked] の値は Spawned の前には読めないので、そのときは 0 を返す
    private bool IsReady => Object != null && Object.IsValid;

    public float DashItemTime => IsReady ? (DashTimer.RemainingTime(Runner) ?? 0f) : 0f;
    public float PaintItemTime => IsReady ? (PaintTimer.RemainingTime(Runner) ?? 0f) : 0f;
    public int ShockwaveCount => IsReady ? shockwaveCount : 0;

    //【変更】Update → FixedUpdateNetwork。時間切れの判定は自分のキャラだけで行う
    public override void FixedUpdateNetwork()
    {
        if (!HasStateAuthority) return;

        if (DashTimer.Expired(Runner))
        {
            DashTimer = TickTimer.None;
            playerStatus.SetDashUnlimited(false);
        }
        if (PaintTimer.Expired(Runner))
        {
            PaintTimer = TickTimer.None;
            playerStatus.SetPaintRangeExpanded(false);
        }
    }
    //【削除】以前の Update(Time.deltaTime で残り時間を減らしていた)
    //void Update()
    //{
    //    if (dashItemTime > 0) { ... }
    //    if (paintItemTime > 0) { ... }
    //}

    public void GetDashItem()
    {
        DashTimer = TickTimer.CreateFromSeconds(Runner, itemDuration); //【変更】
        playerStatus.SetDashUnlimited(true);
    }
    public void GetPaintItem()
    {
        PaintTimer = TickTimer.CreateFromSeconds(Runner, itemDuration); //【変更】
        playerStatus.SetPaintRangeExpanded(true);
    }
    public void GetShockwaveItem()
    {
        shockwaveCount = Mathf.Min(shockwaveCount + 1, maxShockwaveCount);
        Debug.Log("shockwave count: " + shockwaveCount);
    }

    public bool UseShockwaveItem()
    {
        if (shockwaveCount <= 0)
            return false;

        shockwaveCount--;
        return true;
    }
}
