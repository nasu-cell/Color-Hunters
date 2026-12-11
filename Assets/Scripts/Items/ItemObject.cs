using Fusion;
using UnityEngine;

// フィールドに落ちているアイテム
//【変更】ネットワーク対応:持ち主はマスタークライアント(ItemManager が生成する)
// ・触れた判定は「触れたキャラを操作しているPC」で行い、マスタークライアントに「拾いたい」と依頼する
// ・マスタークライアントが先着1人だけに渡して、アイテムを消す
public class ItemObject : NetworkBehaviour //【変更】MonoBehaviour → NetworkBehaviour
{
    [SerializeField] private ItemType itemType;

    public ItemType Type => itemType;

    private bool hasRequested; // 自分がすでに「拾いたい」と依頼したか(拾った人のPCで使う)
    private bool isTaken;      // すでに誰かに渡したか(マスタークライアントで使う)

    private void OnTriggerEnter(Collider other)
    {
        if (Object == null || !Object.IsValid || hasRequested) return;

        //【変更】タグとコンポーネントで判定していた処理を、キャラの PlayerController で判定する形にした
        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null) return;

        // 判定は「触れたキャラを操作しているPC」だけで行う
        // (相手のキャラのコピーが自分の画面で触れても無視する)
        if (!player.HasStateAuthority) return;

        // リスポーン中などは拾えない
        if (player.CurrentState == PlayerController.PlayerState.Respawning) return;

        hasRequested = true;
        HideLocally(); // 自分の画面ではすぐに消して見せる(実際に消えるのはマスタークライアントが決めたあと)
        RPC_RequestPickup();
    }

    // マスタークライアント(このアイテムの持ち主)で実行される
    // info.Source = この RPC を送ってきたプレイヤー
    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    private void RPC_RequestPickup(RpcInfo info = default)
    {
        if (isTaken) return; // すでにほかの人が取った(先着1人だけ)
        isTaken = true;

        // 依頼してきたプレイヤーのキャラを探して、アイテムを渡す
        foreach (PlayerController player in FindObjectsByType<PlayerController>())
        {
            if (player.Object != null && player.Object.IsValid && player.Object.StateAuthority == info.Source)
            {
                player.RPC_ReceiveItem(itemType);
                break;
            }
        }

        Debug.Log($"[Item] {itemType} を {info.Source} に渡しました");
        Runner.Despawn(Object); // 全員の画面から消える
    }

    // 自分の画面でだけ、見た目と当たり判定を消す
    private void HideLocally()
    {
        foreach (Renderer r in GetComponentsInChildren<Renderer>()) r.enabled = false;
        foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;
    }

    //【削除】以前の処理(タグで判定し、拾った人の画面でだけ Destroy していた)
    //private void OnTriggerEnter(Collider other)
    //{
    //    if (other.gameObject.CompareTag("Player"))
    //    {
    //        PlayerInventory playerInventory = other.gameObject.GetComponent<PlayerInventory>();
    //        ...
    //        Destroy(gameObject);
    //    }
    //}
}
