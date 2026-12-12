using UnityEngine;

// 【新規】試合が終わったときに、勝ったら勝利のファンファーレ、負けたら敗北の BGM を流す(ゲームシーンに置く)
// ・GameManager の Phase が Finished に変わった瞬間に1回だけ鳴らす
// ・勝ち負けは「自分の色」と GameManager.WinnerId を比べて、それぞれの画面で決める
// ・待機画面(マッチングシーン)に戻ると、そのシーンの SceneBGM で元の BGM に戻る
public class MatchResultSound : MonoBehaviour
{
    [SerializeField] private AudioClip winFanfare;  // 勝利のファンファーレ
    [SerializeField] private bool loopWin = false;  // ファンファーレは1回だけ鳴らす
    [SerializeField] private AudioClip loseBGM;     // 敗北の BGM
    [SerializeField] private bool loopLose = true;
    [SerializeField] private AudioClip drawBGM;     // 引き分け(空なら BGM を止める)
    [SerializeField] private bool loopDraw = true;

    private bool hasPlayed;

    private void Update()
    {
        GameManager gameManager = GameManager.Instance;
        if (gameManager == null || gameManager.Object == null || !gameManager.Object.IsValid) return;

        if (gameManager.Phase != GameManager.GamePhase.Finished)
        {
            hasPlayed = false;
            return;
        }
        if (hasPlayed) return;

        int myId = GetMyPlayerId();
        if (myId < 0) return; // 自分の色がまだわからない

        hasPlayed = true;

        AudioManager audio = AudioManager.Instance;
        if (audio == null) return;

        if (gameManager.WinnerId == -1)
        {
            audio.PlayBGM(drawBGM, loopDraw);
        }
        else if (gameManager.WinnerId == myId)
        {
            audio.PlayBGM(winFanfare, loopWin);
        }
        else
        {
            audio.PlayBGM(loseBGM, loopLose);
        }
    }

    // 自分の色(0=赤, 1=青)。わからなければ -1
    private int GetMyPlayerId()
    {
        // マッチングから来たとき:PlayerSession の Slot(キャラの色を決めている番号)
        if (PlayerSession.Local != null) return PlayerSession.Local.Slot;

        // テストシーンを直接再生したとき:自分のキャラの PlayerId
        foreach (PlayerStatus status in FindObjectsByType<PlayerStatus>())
        {
            if (status.Object != null && status.Object.IsValid && status.HasStateAuthority)
            {
                return status.PlayerId;
            }
        }
        return -1;
    }
}
