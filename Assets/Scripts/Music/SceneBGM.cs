using UnityEngine;

// 【新規】シーンに置くと、そのシーンが始まったときに BGM を流す
// ・タイトル、マッチング、ゲームのシーンにそれぞれ置き、流したい曲を設定する
// ・前のシーンと同じ曲なら、途切れずにそのまま流れ続ける
// ・Clip を空にすると、BGM を止める
public class SceneBGM : MonoBehaviour
{
    [SerializeField] private AudioClip clip;

    private void Start()
    {
        AudioManager.Instance?.PlayBGM(clip);
    }
}
