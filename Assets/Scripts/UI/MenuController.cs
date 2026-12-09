using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// +ボタン(UI の Map の Menu)で開くメニュー
// ・シーンをまたいで残る共通の UI(SystemUI)に付ける
// ・開いている間は OpenChanged で知らせる(PlayerInputHandler が GamePlay の Map を止める)
// ・オンラインなので、メニューを開いても試合そのものは止まらない
public class MenuController : MonoBehaviour
{
    public static MenuController Instance { get; private set; }

    // メニューが開いているか(どこからでも確認できる)
    public static bool IsOpen => Instance != null && Instance.isOpen;

    // メニューが開いた(true)・閉じた(false)ときに呼ばれる
    public static event Action<bool> OpenChanged;

    [Header("パネル")]
    [SerializeField] private GameObject menuRoot;          // メニュー全体(暗い背景を含む)
    [SerializeField] private GameObject mainPanel;         // [オプション] [マッチを抜ける] [閉じる]
    [SerializeField] private GameObject optionsPanel;      // 音量の調整
    [SerializeField] private GameObject confirmLeavePanel; // 「マッチを抜けますか?」

    [Header("ボタン")]
    [SerializeField] private Button leaveMatchButton;      // 部屋にいるときだけ押せる

    [Header("設定")]
    // +ボタンでメニューを開かないシーン(タイトルは専用のオプションボタンを使う)
    [SerializeField] private string[] disabledSceneNames = { "TitleScene" };

    private PlayerInputActions inputActions;
    private bool isOpen;
    private bool openedOptionsDirectly; // タイトルから直接オプションを開いたか

    private void Awake()
    {
        // すでにあれば、あとから来た方は消える(シーンをまたいで1つだけ)
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        inputActions = new PlayerInputActions();
        menuRoot.SetActive(false);
    }

    private void OnEnable()
    {
        if (Instance != this) return;
        inputActions.UI.Enable();
        InputDeviceFilter.Apply(inputActions);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        if (Instance != this) return;
        inputActions.UI.Disable();
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance != this) return;
        inputActions.Dispose();
        Instance = null;
    }

    private void Update()
    {
        // +ボタン(Esc)で開く・閉じる
        if (inputActions.UI.Menu.WasPressedThisFrame())
        {
            if (isOpen) Close();
            else if (CanOpenInThisScene()) OpenMain();
            return;
        }

        if (!isOpen) return;

        // 戻るボタンで1つ前の画面へ
        if (inputActions.UI.Cancel.WasPressedThisFrame())
        {
            Back();
        }

        // 「マッチを抜ける」は部屋にいるときだけ押せる
        if (leaveMatchButton != null)
        {
            leaveMatchButton.interactable = IsInRoom();
        }
    }

    // ===== 開く・閉じる =====

    // メインのメニューを開く(+ボタン)
    public void OpenMain()
    {
        openedOptionsDirectly = false;
        SetOpen(true);
        ShowPanel(mainPanel);
    }

    // オプションを直接開く(タイトル画面の「オプション」ボタンから呼ぶ)
    public void OpenOptions()
    {
        openedOptionsDirectly = true;
        SetOpen(true);
        ShowPanel(optionsPanel);
    }

    public void Close()
    {
        SetOpen(false);
    }

    // 1つ前の画面に戻る
    private void Back()
    {
        bool onSubPanel = optionsPanel.activeSelf || confirmLeavePanel.activeSelf;
        if (onSubPanel && !openedOptionsDirectly)
        {
            ShowPanel(mainPanel);
        }
        else
        {
            Close();
        }
    }

    private void SetOpen(bool open)
    {
        if (isOpen == open) return;
        isOpen = open;
        menuRoot.SetActive(open);
        OpenChanged?.Invoke(open);
    }

    private void ShowPanel(GameObject panel)
    {
        mainPanel.SetActive(panel == mainPanel);
        optionsPanel.SetActive(panel == optionsPanel);
        confirmLeavePanel.SetActive(panel == confirmLeavePanel);
    }

    // シーンが切り替わったら閉じる(試合開始などで自動で切り替わったとき用)
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (isOpen) Close();
    }

    private bool CanOpenInThisScene()
    {
        string sceneName = SceneManager.GetActiveScene().name;
        return Array.IndexOf(disabledSceneNames, sceneName) < 0;
    }

    private static bool IsInRoom()
    {
        NetworkManager networkManager = NetworkManager.Instance;
        return networkManager != null && networkManager.State == NetworkManager.ConnectionState.Connected;
    }

    // ===== ボタンの onClick に設定する =====

    public void OnOptionsButton() => ShowPanel(optionsPanel);
    public void OnLeaveMatchButton() => ShowPanel(confirmLeavePanel);
    public void OnCloseButton() => Close();
    public void OnBackButton() => Back();
    public void OnConfirmLeaveNo() => ShowPanel(mainPanel);

    public void OnConfirmLeaveYes()
    {
        Close();
        if (NetworkManager.Instance != null)
        {
            NetworkManager.Instance.LeaveMatch(NetworkManager.LeaveReason.SelfLeft);
        }
    }
}
