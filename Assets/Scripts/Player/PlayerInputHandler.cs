using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInputHandler : MonoBehaviour
{
    //【変更】デバイスの絞り込みは共通部品 InputDeviceFilter に移した
    // ここではタグや起動引数の指定がないときに使う値だけを設定する
    [SerializeField] private InputDeviceFilter.DeviceMode deviceMode = InputDeviceFilter.DeviceMode.All;

    private PlayerInputActions inputActions;
    private PlayerController controller;
    private bool isDash;
    private void Awake()
    {
        inputActions = new PlayerInputActions();
        controller = GetComponent<PlayerController>();
    }
    private void OnEnable()
    {
        //【変更】試合中の操作に使う GamePlay の Map だけを有効にする
        // (UI の Map はマッチング待機画面や結果画面で、別のスクリプトが使う)
        inputActions.GamePlay.Enable();
        InputDeviceFilter.Apply(inputActions, deviceMode); //【変更】共通部品で絞り込む

        //【追加】メニューが開いたら GamePlay の Map を止める
        MenuController.OpenChanged += OnMenuOpenChanged;
        if (MenuController.IsOpen) OnMenuOpenChanged(true);
    }
    private void OnDisable()
    {
        MenuController.OpenChanged -= OnMenuOpenChanged; //【追加】
        inputActions.GamePlay.Disable(); //【変更】
    }

    //【追加】メニューが開いている間は GamePlay の Map を止め、閉じたら戻す
    private void OnMenuOpenChanged(bool isOpen)
    {
        if (isOpen)
        {
            inputActions.GamePlay.Disable();
            controller.SetMoveInput(Vector3.zero, false); // 移動を止める
        }
        else
        {
            inputActions.GamePlay.Enable();
        }
    }
    private void OnDestroy()
    {
        inputActions.Dispose(); //【追加】使い終わったら解放する
    }
    void Update()
    {
        // 試合中でなければ操作できない
        if (GameManager.Instance != null && !GameManager.Instance.IsPlaying)
        {
            controller.SetMoveInput(Vector3.zero, false);
            return;
        }

        Vector2 input = inputActions.GamePlay.Move.ReadValue<Vector2>();
        Vector3 direction = new Vector3(input.x, 0, input.y);

        //ベクトルの正規化
        direction = Vector3.ClampMagnitude(direction, 1f);

        // ダッシュ
        isDash = inputActions.GamePlay.Dash.IsPressed();
        controller.SetMoveInput(direction, isDash);

        // 近接攻撃
        if (inputActions.GamePlay.Punch.WasPressedThisFrame())
        {
            controller.Attack();
        }

        //射撃攻撃
        if (inputActions.GamePlay.Shot.WasPressedThisFrame())
        {
            controller.StartCharging();
        }
        if (inputActions.GamePlay.Shot.WasReleasedThisFrame())
        {
            controller.ReleaseShot();
        }

        //地雷設置
        if (inputActions.GamePlay.Mine.WasPressedThisFrame())
        {
            controller.SetMine();
        }

        // ジャンプ
        if (inputActions.GamePlay.Jump.WasPressedThisFrame())
        {
            controller.Jump();
        }

        // アイテム使用
        if (inputActions.GamePlay.UseItem.WasPressedThisFrame())
        {
            controller.UseItem();
        }

        //【削除】メニューは MenuController が UI の Map の Menu(+ボタン)で開くので、ここでは扱わない
        //if (inputActions.GamePlay.Pause.WasPressedThisFrame())
        //{
        //    Debug.Log("Pause");
        //}
    }

    //【削除】ResolveDeviceMode と ApplyDeviceMode は InputDeviceFilter に移した
}
