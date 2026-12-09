using UnityEngine;
using UnityEngine.InputSystem.UI;

// EventSystem に付ける:UI の操作にも、入力デバイスの絞り込み(キーボード側/パッド側)をかける
// (Input System UI Input Module は、自分専用の InputActionAsset を使って UI を操作するため、
//  PlayerInputHandler などとは別に絞り込む必要がある)
[RequireComponent(typeof(InputSystemUIInputModule))]
public class UIInputSetup : MonoBehaviour
{
    private void Awake()
    {
        InputSystemUIInputModule module = GetComponent<InputSystemUIInputModule>();
        if (module.actionsAsset == null)
        {
            Debug.LogWarning("[UI] Input System UI Input Module に Actions Asset が設定されていません");
            return;
        }
        InputDeviceFilter.Apply(module.actionsAsset);
    }
}
