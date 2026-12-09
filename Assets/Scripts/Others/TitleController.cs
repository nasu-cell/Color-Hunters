using UnityEngine;
using UnityEngine.SceneManagement;

// タイトル画面
//【変更】決定ボタンを直接見るのをやめて、UI のボタン(onClick)から呼ばれる形にした
// (EventSystem が「選択中のボタンを押す」ので、直接見ていると二重に反応してしまうため)
public class TitleController : MonoBehaviour
{
    [SerializeField] private string matchingSceneName = "MatchingScene";

    private bool isLoading; // 二重にシーンを読み込まないためのフラグ

    //【追加】「マッチングへ」ボタンの onClick に設定する
    public void OnStartButton()
    {
        if (isLoading) return;
        isLoading = true;
        SceneManager.LoadScene(matchingSceneName);
    }

    //【追加】「オプション」ボタンの onClick に設定する(共通のメニューのオプション画面を開く)
    public void OnOptionsButton()
    {
        if (MenuController.Instance != null)
        {
            MenuController.Instance.OpenOptions();
        }
    }

    //【追加】「ゲーム終了」ボタンの onClick に設定する(任意)
    public void OnQuitButton()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    //【削除】PlayerInputActions を使って Submit を直接見る処理は削除した
}
