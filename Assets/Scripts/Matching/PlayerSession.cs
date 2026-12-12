using System.Collections.Generic;
using Fusion;
using UnityEngine;

// プレイヤーの「席」のようなもの(1人に1つ)
// ・接続したときに各自が自分の分を Spawn し、シーンをまたいで残る
// ・Ready の状態と、赤/青のどちらかを持つ
// ・キャラ(ゲームシーンにだけ存在する)とは別物
public class PlayerSession : NetworkBehaviour
{
    // 今いる全員の PlayerSession(全員のPCで同じ一覧になる)
    public static readonly List<PlayerSession> All = new List<PlayerSession>();
    // 自分の PlayerSession
    public static PlayerSession Local { get; private set; }

    // Ready かどうか(自分で書き込む)
    [Networked, OnChangedRender(nameof(OnReadyChanged))]
    public NetworkBool IsReady { get; set; }

    // 0=赤, 1=青
    [Networked] public int Slot { get; set; }

    //【追加】試合の結果画面で「待機画面に戻りたい」と押したか(自分で書き込む)
    [Networked] public NetworkBool WantsReturn { get; set; }

    public string ColorName => Slot == 0 ? "赤" : "青";

    public override void Spawned()
    {
        // シーンを切り替えても消えないようにする
        Runner.MakeDontDestroyOnLoad(gameObject);

        All.Add(this);

        if (HasStateAuthority)
        {
            Local = this;
            //【変更】赤・青は FixedUpdateNetwork で決める(下を参照)
            // 以前は「プレイヤー番号の偶数・奇数」で決めていたが、番号は入り直すたびに増えるので、
            // 2人とも同じ色(同じ出現位置)になることがあった
            //Slot = Runner.LocalPlayer.AsIndex % 2;
            Slot = 0;
            IsReady = false;
        }

        name = $"PlayerSession_{Object.StateAuthority}";
        Debug.Log($"[Session] {name} が参加 ({(HasStateAuthority ? "自分" : "相手")})");
    }

    //【追加】赤・青を決める(自分の PlayerSession だけが、自分の Slot を書き込む)
    // 部屋にいる人を「プレイヤー番号の小さい順」に並べて、自分が何番目かを Slot にする
    // → 番号が小さい方(先に入った方)が赤、大きい方が青。2人とも同じ計算をするので、必ず別の色になる
    public override void FixedUpdateNetwork()
    {
        if (!HasStateAuthority) return;

        int myNumber = Object.StateAuthority.PlayerId;
        int rank = 0;
        foreach (PlayerSession other in All)
        {
            if (other == this || other.Object == null || !other.Object.IsValid) continue;
            if (other.Object.StateAuthority.PlayerId < myNumber) rank++;
        }

        int newSlot = rank % 2;
        if (Slot != newSlot) Slot = newSlot;
    }

    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        All.Remove(this);
        if (Local == this) Local = null;
    }

    // Ready を切り替える(自分の PlayerSession でだけ有効)
    public void SetReady(bool ready)
    {
        if (!HasStateAuthority) return;
        IsReady = ready;
    }

    //【追加】結果画面で「戻りたい」を設定する(自分の PlayerSession でだけ有効)
    public void SetWantsReturn(bool value)
    {
        if (!HasStateAuthority) return;
        WantsReturn = value;
    }

    //【追加】Ready と WantsReturn を両方 false に戻す(試合の開始時と、待機画面に戻ったときに使う)
    public void ResetFlags()
    {
        if (!HasStateAuthority) return;
        IsReady = false;
        WantsReturn = false;
    }

    private void OnReadyChanged()
    {
        Debug.Log($"[Session] {ColorName} の Ready = {(bool)IsReady}");
    }

    // 全員がそろっていて、全員が Ready か
    public static bool AreAllReady(int requiredPlayers)
    {
        if (All.Count < requiredPlayers) return false;
        foreach (PlayerSession session in All)
        {
            if (!session.IsReady) return false;
        }
        return true;
    }

    //【追加】全員がそろっていて、全員が「戻りたい」を押したか
    public static bool AreAllWantingReturn(int requiredPlayers)
    {
        if (All.Count < requiredPlayers) return false;
        foreach (PlayerSession session in All)
        {
            if (!session.WantsReturn) return false;
        }
        return true;
    }

    //【追加】一覧を空にする(部屋を抜けたときに使う)
    public static void ClearAll()
    {
        All.Clear();
        Local = null;
    }

#if UNITY_EDITOR
    // エディタで再生し直したときに、前回の一覧が残らないようにする
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        All.Clear();
        Local = null;
    }
#endif
}
