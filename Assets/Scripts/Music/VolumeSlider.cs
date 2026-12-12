using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 【新規】オプション画面の音量スライダー(Slider と同じ GameObject に付ける)
// ・開いたときに、保存されている音量をスライダーに反映する
// ・動かすと AudioManager に音量を伝える(保存も AudioManager が行う)
// ・SE のスライダーは、動かしたときに試しの音を鳴らすと音量がわかりやすい
//【変更】スライダーは 0〜maxStep(初期値 10)の整数で動かす。AudioManager には 0〜1 に直して伝える
[RequireComponent(typeof(Slider))]
public class VolumeSlider : MonoBehaviour
{
    private enum VolumeType { BGM, SE }

    [SerializeField] private VolumeType type;
    [SerializeField] private int maxStep = 10;       //【追加】スライダーの最大値(0〜10 の11段階)
    [SerializeField] private TMP_Text valueText;     // 「7」のような数字の表示(なくてもよい)
    [SerializeField] private AudioClip previewSE;    // SE のスライダーを動かしたときに鳴らす音(なくてもよい)

    private Slider slider;
    private bool isRefreshing; // 値を反映している間は、変更の通知を無視する

    private void Awake()
    {
        slider = GetComponent<Slider>();
        //【変更】0〜maxStep の整数だけを取るようにする
        // (Whole Numbers がオンのまま最大値が 1 だと、0 か 1 にしかならなかった)
        slider.minValue = 0f;
        slider.maxValue = maxStep;
        slider.wholeNumbers = true;
        slider.onValueChanged.AddListener(OnValueChanged);
    }

    // オプション画面を開くたびに呼ばれる
    private void OnEnable()
    {
        AudioManager audio = AudioManager.Instance;
        if (audio == null) return;

        isRefreshing = true;
        float volume = type == VolumeType.BGM ? audio.BGMVolume : audio.SEVolume; // 0〜1
        slider.value = Mathf.Round(volume * maxStep);                               //【変更】0〜10 に直す
        isRefreshing = false;
        UpdateText();
    }

    private void OnDestroy()
    {
        if (slider != null) slider.onValueChanged.RemoveListener(OnValueChanged);
    }

    private void OnValueChanged(float value)
    {
        UpdateText();
        if (isRefreshing) return;

        AudioManager audio = AudioManager.Instance;
        if (audio == null) return;

        value /= maxStep; //【追加】0〜10 → 0〜1 に直して AudioManager に伝える

        if (type == VolumeType.BGM)
        {
            audio.SetBGMVolume(value);
        }
        else
        {
            audio.SetSEVolume(value);
            audio.PlaySE(previewSE); // 今の音量で試しに鳴らす
        }
    }

    private void UpdateText()
    {
        if (valueText != null)
        {
            valueText.text = Mathf.RoundToInt(slider.value).ToString(); //【変更】0〜10 をそのまま表示
        }
    }
}
