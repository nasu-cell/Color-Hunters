using UnityEngine;
using UnityEngine.Audio;

// 【新規】BGM と SE を鳴らす窓口(シーンをまたいで1つだけ残る)
// ・AudioMixer の BGM グループと SE グループで、音量を別々に調整する
// ・音量は PlayerPrefs に保存し、次に起動したときも同じ音量にする
// ・音を鳴らすだけで、通信はしない。オンラインで「相手の画面でも鳴らす」には、
//   全員の画面で起きるきっかけ(OnChangedRender、全員に送る RPC、アニメーションイベント)から呼ぶ
//
// 使い方:
//   AudioManager.Instance?.PlayBGM(clip);   // BGM を切り替える(同じ曲なら何もしない)
//   AudioManager.Instance?.PlaySE(clip);    // SE を1回鳴らす
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("AudioMixer")]
    [SerializeField] private AudioMixer mixer;
    [SerializeField] private string bgmVolumeParameter = "BGMVolume"; // Mixer で公開(Expose)した名前
    [SerializeField] private string seVolumeParameter = "SEVolume";

    [Header("鳴らす場所(Output に Mixer のグループを設定しておく)")]
    [SerializeField] private AudioSource bgmSource; // Output = BGM グループ、Loop にチェック
    [SerializeField] private AudioSource seSource;  // Output = SE グループ

    [Header("音量の初期値(0〜1)")]
    [SerializeField, Range(0f, 1f)] private float defaultBGMVolume = 0.7f;
    [SerializeField, Range(0f, 1f)] private float defaultSEVolume = 0.8f;

    private const string BGMKey = "Volume_BGM"; // PlayerPrefs に保存するときの名前
    private const string SEKey = "Volume_SE";

    public float BGMVolume { get; private set; }
    public float SEVolume { get; private set; }

    private void Awake()
    {
        // すでにあれば、あとから来た方は消える(SystemUI と同じ作り)
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        BGMVolume = PlayerPrefs.GetFloat(BGMKey, defaultBGMVolume);
        SEVolume = PlayerPrefs.GetFloat(SEKey, defaultSEVolume);
    }

    private void Start()
    {
        if (Instance != this) return;

        // AudioMixer への書き込みは Awake では効かないことがあるので、Start で行う
        ApplyVolume(bgmVolumeParameter, BGMVolume);
        ApplyVolume(seVolumeParameter, SEVolume);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // ===== BGM =====

    // BGM を切り替える(同じ曲がすでに流れていれば、最初からやり直さない)
    //【変更】loop = false にすると1回だけ流す(勝利のファンファーレなど)
    public void PlayBGM(AudioClip clip, bool loop = true)
    {
        if (bgmSource == null) return;

        if (clip == null)
        {
            StopBGM();
            return;
        }
        if (bgmSource.clip == clip && bgmSource.isPlaying) return;

        bgmSource.clip = clip;
        bgmSource.loop = loop;
        bgmSource.Play();
    }

    public void StopBGM()
    {
        if (bgmSource != null) bgmSource.Stop();
    }

    // ===== SE =====

    // SE を1回鳴らす(同時にいくつ鳴らしてもよい)
    // volumeScale:この音だけ小さくしたいとき(0〜1)
    public void PlaySE(AudioClip clip, float volumeScale = 1f)
    {
        if (seSource == null || clip == null) return;
        seSource.PlayOneShot(clip, volumeScale);
    }

    // ===== 音量(オプション画面のスライダーから呼ばれる) =====

    public void SetBGMVolume(float volume)
    {
        BGMVolume = Mathf.Clamp01(volume);
        ApplyVolume(bgmVolumeParameter, BGMVolume);
        PlayerPrefs.SetFloat(BGMKey, BGMVolume);
    }

    public void SetSEVolume(float volume)
    {
        SEVolume = Mathf.Clamp01(volume);
        ApplyVolume(seVolumeParameter, SEVolume);
        PlayerPrefs.SetFloat(SEKey, SEVolume);
    }

    // 0〜1 の音量を、AudioMixer の単位(デシベル:-80〜0)に直して設定する
    // 人の耳は音の大きさを「倍率」で感じるので、そのまま比例させると小さい音量の変化がわかりにくい
    // → log10 を使って変換する(0.5 で約 -6dB、0.1 で -20dB)
    private void ApplyVolume(string parameter, float volume)
    {
        if (mixer == null) return;
        float db = volume <= 0.0001f ? -80f : Mathf.Log10(volume) * 20f;
        mixer.SetFloat(parameter, db);
    }

    private void OnApplicationQuit()
    {
        PlayerPrefs.Save(); // 念のため、終了時に保存を確定する
    }
}
