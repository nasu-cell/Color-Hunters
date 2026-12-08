using UnityEngine;

public class TilePaintSystem : MonoBehaviour
{
    //【追加】塗る依頼を送る最短の間隔(秒)。送りすぎを防ぐ
    [SerializeField] private float requestInterval = 0.1f;

    private PlayerStatus playerStatus;
    private PlayerController playerController;
    private float nextRequestTime; //【追加】

    private void Awake()
    {
        playerStatus = GetComponent<PlayerStatus>();
        playerController = GetComponent<PlayerController>();
    }
    private void Update()
    {
        //【追加】塗るのは自分のキャラだけ(相手のキャラのコピーでは塗らない)
        if (playerController.Object == null || !playerController.HasStateAuthority)
        {
            return;
        }

        //【追加】試合中でなければ塗らない
        if (GameManager.Instance != null && !GameManager.Instance.IsPlaying)
        {
            return;
        }

        Vector3 center = transform.position;
        Vector3 halfExtents = playerStatus.PaintRange / 2f;

        if (playerStatus.IsPaintRangeExpanded)
        {
            halfExtents *= 3f;
        }
        if (playerController.CurrentState != PlayerController.PlayerState.Normal)
        {
            return;
        }
        PaintTiles(center, halfExtents);
    }
    public void PaintTiles(Vector3 center, Vector3 halfExtents)
    {
        //【変更】直接塗るのではなく、まだ自分の色でないタイルがあるときだけ TileManager に依頼する
        Collider[] hits = Physics.OverlapBox(center, halfExtents);

        bool needPaint = false;
        foreach (Collider hit in hits)
        {
            Tile tile = hit.GetComponent<Tile>();

            if (tile == null) continue;

            if (tile.OwnerId != playerStatus.PlayerId)
            {
                needPaint = true;
                break;
            }
            //tile.Paint(playerStatus.PlayerId, playerStatus.PlayerColor);
        }

        if (!needPaint) return;
        if (Time.time < nextRequestTime) return;
        nextRequestTime = Time.time + requestInterval;

        if (TileManager.Instance != null)
        {
            TileManager.Instance.RequestPaint(center, halfExtents, playerStatus.PlayerId);
        }
    }
}
