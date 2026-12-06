using UnityEngine;

// リスポーン地点と設定値をまとめて持つ(シーンに1つ置く)
// 【変更】以前はシーンに置いたプレイヤーを参照してHPを監視していたが、
//         オンラインではプレイヤーがあとから生成されるので、
//         「リスポーンの判定は各プレイヤー(PlayerController)が自分で行い、
//           ここはリスポーン地点と設定値を渡すだけ」の役割に変更した
public class RespawnManager : MonoBehaviour
{
    //【追加】どこからでも参照できるようにする
    public static RespawnManager Instance { get; private set; }

    //【追加】リスポーン地点(要素の番号 = プレイヤーID。0=赤, 1=青)
    [SerializeField] private Transform[] respawnPoints;
    //【追加】リスポーンしてから動けるようになるまでの秒数
    [SerializeField] private float respawnDelay = 3f;
    //【追加】この高さより下に落ちたらリスポーンする
    [SerializeField] private float fallY = -10f;

    public float RespawnDelay => respawnDelay;
    public float FallY => fallY;

    //【削除】シーンに置いたプレイヤーへの参照(オンラインでは使えない)
    //[SerializeField] PlayerStatus playerStatus0;
    //[SerializeField] PlayerStatus playerStatus1;
    //[SerializeField] PlayerController playerController0;
    //[SerializeField] PlayerController playerController1;

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    //【追加】プレイヤーIDに対応するリスポーン地点を返す
    public Vector3 GetRespawnPosition(int playerId)
    {
        if (respawnPoints == null || respawnPoints.Length == 0)
        {
            return Vector3.up;
        }
        return respawnPoints[playerId % respawnPoints.Length].position;
    }

    //【削除】HPの監視は PlayerController が自分のキャラについて行う
    //void Update()
    //{
    //    if(playerStatus0.CurrentHP <= 0 && playerController0.CurrentState != PlayerController.PlayerState.Respawning)
    //    {
    //        playerStatus0.ResetHP();
    //        playerController0.StartRespawn();
    //    }
    //    if (playerStatus1.CurrentHP <= 0 && playerController1.CurrentState != PlayerController.PlayerState.Respawning)
    //    {
    //        playerStatus1.ResetHP();
    //        playerController1.StartRespawn();
    //    }
    //}
}
