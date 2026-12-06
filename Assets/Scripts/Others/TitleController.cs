using UnityEngine;
using UnityEngine.SceneManagement;

// タイトル画面:決定ボタンでマッチング待機シーンへ移る(この時点ではまだ接続しない)
public class TitleController : MonoBehaviour
{
    [SerializeField] private string matchingSceneName = "MatchingScene";

    private PlayerInputActions inputActions;
    private bool isLoading; // 二重にシーンを読み込まないためのフラグ

    private void Awake()
    {
        inputActions = new PlayerInputActions();
    }

    private void OnEnable()
    {
        // タイトルでは UI の Map だけを使う
        inputActions.UI.Enable();
        // MPPM のタグ(Keyboard / Gamepad)に合わせて、反応するデバイスを絞り込む
        InputDeviceFilter.Apply(inputActions);
    }

    private void OnDisable()
    {
        inputActions.UI.Disable();
    }

    private void OnDestroy()
    {
        inputActions.Dispose();
    }

    private void Update()
    {
        if (isLoading) return;

        if (inputActions.UI.Submit.WasPressedThisFrame())
        {
            isLoading = true;
            SceneManager.LoadScene(matchingSceneName);
        }
    }
}
