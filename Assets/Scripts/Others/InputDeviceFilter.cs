using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;
#if UNITY_EDITOR
using Unity.Multiplayer.PlayMode;
#endif

// 入力デバイスの絞り込みをまとめた共通部品
// 1台のPCで2人分テストするときに「キーボード側」「パッド側」を分けるために使う
// (PlayerInputHandler、マッチング待機画面の入力など、どこからでも使える)
public static class InputDeviceFilter
{
    public enum DeviceMode
    {
        All,               // 全デバイス(本番・2台のPCで遊ぶとき)
        KeyboardMouseOnly, // キーボード&マウスのみ
        GamepadOnly,       // ゲームパッドのみ
    }

    private static bool isResolved;
    private static DeviceMode? overrideMode; // 起動引数やMPPMのタグで指定されたモード(なければ null)

    // 使うデバイスモードを返す
    // 優先順位: MPPMのタグ(エディタのみ) > 起動引数(ビルド) > fallback(呼び出し側の設定)
    public static DeviceMode GetMode(DeviceMode fallback = DeviceMode.All)
    {
        Resolve();
        return overrideMode ?? fallback;
    }

    // InputActions が反応するデバイスを制限する
    //【変更】PlayerInputActions だけでなく、InputActionAsset(UI の入力モジュールが使うもの)にも使えるようにした
    // (どちらも IInputActionCollection という共通の型を持っている)
    public static void Apply(IInputActionCollection inputActions, DeviceMode fallback = DeviceMode.All)
    {
        DeviceMode mode = GetMode(fallback);

        if (mode == DeviceMode.All)
        {
            inputActions.devices = null; // 制限なし
            return;
        }

        var list = new List<InputDevice>();
        if (mode == DeviceMode.KeyboardMouseOnly)
        {
            if (Keyboard.current != null) list.Add(Keyboard.current);
            if (Mouse.current != null) list.Add(Mouse.current);
        }
        else
        {
            foreach (var pad in Gamepad.all) list.Add(pad);
        }
        inputActions.devices = new ReadOnlyArray<InputDevice>(list.ToArray());
    }

    // 起動引数とMPPMのタグを一度だけ読む(このPC/このウィンドウで共通)
    private static void Resolve()
    {
        if (isResolved) return;
        isResolved = true;

        // ビルド版: 起動引数 -inputDevice keyboard / gamepad / all
        string[] args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] != "-inputDevice") continue;
            switch (args[i + 1].ToLower())
            {
                case "keyboard": overrideMode = DeviceMode.KeyboardMouseOnly; break;
                case "gamepad": overrideMode = DeviceMode.GamepadOnly; break;
                case "all": overrideMode = DeviceMode.All; break;
            }
        }

#if UNITY_EDITOR
        // エディタ: Multiplayer Play Mode のPlayer Tagで切り替える
        var tags = CurrentPlayer.Tags;
        if (tags.Contains("Keyboard")) overrideMode = DeviceMode.KeyboardMouseOnly;
        if (tags.Contains("Gamepad")) overrideMode = DeviceMode.GamepadOnly;

        //【追加】ParrelSync のクローン側のエディタかどうかで切り替える
        // ParrelSync はクローンのプロジェクトのフォルダに「.clone」というファイルを置くので、それで判定する
        // クローンの Arguments に keyboard / gamepad / all を書けば、それに従う(空ならゲームパッドのみ)
        string projectRoot = Directory.GetParent(Application.dataPath).FullName;
        if (File.Exists(Path.Combine(projectRoot, ".clone")))
        {
            overrideMode = DeviceMode.GamepadOnly;

            string argumentPath = Path.Combine(projectRoot, ".parrelsyncarg");
            if (File.Exists(argumentPath))
            {
                string argument = File.ReadAllText(argumentPath).Trim().ToLower();
                if (argument == "keyboard") overrideMode = DeviceMode.KeyboardMouseOnly;
                else if (argument == "all") overrideMode = DeviceMode.All;
            }
        }
#endif

        Debug.Log($"[Input] DeviceMode override = {(overrideMode.HasValue ? overrideMode.Value.ToString() : "なし")}");
    }

#if UNITY_EDITOR
    // エディタで「Enter Play Mode Options(ドメインリロードなし)」を使っている場合に、
    // 前回の再生の値が残らないようにする
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        isResolved = false;
        overrideMode = null;
    }
#endif
}
