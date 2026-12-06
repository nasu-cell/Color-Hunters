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

    public string ColorName => Slot == 0 ? "赤" : "青";

    public override void Spawned()
    {
        // シーンを切り替えても消えないようにする
        Runner.MakeDontDestroyOnLoad(gameObject);

        All.Add(this);

        if (HasStateAuthority)
        {
            Local = this;
            // 参加した順番で赤・青を決める(1人目=赤, 2人目=青)
            Slot = Runner.LocalPlayer.AsIndex % 2;
            IsReady = false;
        }

        name = $"PlayerSession_{Object.StateAuthority}";
        Debug.Log($"[Session] {name} が参加 ({(HasStateAuthority ? "自分" : "相手")})");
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
