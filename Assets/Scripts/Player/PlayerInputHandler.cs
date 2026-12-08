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
    }
    private void OnDisable()
    {
        inputActions.GamePlay.Disable(); //【変更】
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

        // ポーズ
        if (inputActions.GamePlay.Pause.WasPressedThisFrame())
        {
            Debug.Log("Pause");
        }
    }

    //【削除】ResolveDeviceMode と ApplyDeviceMode は InputDeviceFilter に移した
}
