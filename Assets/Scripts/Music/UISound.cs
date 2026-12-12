using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// 【新規】画面のボタンの SE(EventSystem の Prefab に付ける。各シーンに1つ)
// ・選択の移動:スティックや十字キーで、選んでいるボタンが変わったとき
// ・決定     :ボタンが押されたとき(決定ボタンでもマウスのクリックでも)
// ・戻る     :戻るボタン(Cancel)が押されたとき
// ボタン1つ1つに設定しなくても、シーンにあるボタン全部で鳴る
// (メニューなど、シーンをまたいで残る SystemUI のボタンも含む)
[RequireComponent(typeof(EventSystem))]
public class UISound : MonoBehaviour
{
    [SerializeField] private AudioClip selectSE;  // 選択の移動
    [SerializeField] private AudioClip submitSE;  // 決定
    [SerializeField] private AudioClip cancelSE;  // 戻る(なくてもよい)

    private EventSystem eventSystem;
    private InputSystemUIInputModule inputModule;
    private GameObject lastSelected;
    private readonly List<Button> hookedButtons = new List<Button>(); // 決定の SE を付けたボタン

    private void Awake()
    {
        eventSystem = GetComponent<EventSystem>();
        inputModule = GetComponent<InputSystemUIInputModule>();
    }

    private void Start()
    {
        // シーンにあるボタン(非表示のパネルの中も含む)に、押されたら SE を鳴らす処理を付ける
        // onClick は、決定ボタンでもマウスのクリックでも呼ばれる
        foreach (Button button in FindObjectsByType<Button>(FindObjectsInactive.Include))
        {
            button.onClick.AddListener(PlaySubmit);
            hookedButtons.Add(button);
        }
        lastSelected = eventSystem.currentSelectedGameObject;
    }

    private void OnDestroy()
    {
        // シーンが切り替わってこの UISound が消えるときは、付けた処理を外す
        // (外さないと、残り続ける SystemUI のボタンで、次のシーンの UISound と二重に鳴る)
        foreach (Button button in hookedButtons)
        {
            if (button != null) button.onClick.RemoveListener(PlaySubmit);
        }
        hookedButtons.Clear();
    }

    private void Update()
    {
        // 選択の移動:選んでいるボタンが変わったら鳴らす
        GameObject current = eventSystem.currentSelectedGameObject;
        if (current != lastSelected)
        {
            // 前に選んでいたボタンがまだ見えているときだけ鳴らす
            // = 同じ画面の中での移動。画面が切り替わって最初のボタンが自動で選ばれたときは鳴らさない
            if (current != null && lastSelected != null && lastSelected.activeInHierarchy)
            {
                AudioManager.Instance?.PlaySE(selectSE);
            }
            lastSelected = current;
        }

        // 戻る:何かのボタンを選んでいる(画面が出ている)ときに Cancel が押されたら鳴らす
        // (UI の入力デバイスの設定に合わせるため、EventSystem の Cancel を使う)
        if (cancelSE != null && current != null && inputModule != null &&
            inputModule.cancel != null && inputModule.cancel.action != null &&
            inputModule.cancel.action.WasPressedThisFrame())
        {
            AudioManager.Instance?.PlaySE(cancelSE);
        }
    }

    private void PlaySubmit()
    {
        AudioManager.Instance?.PlaySE(submitSE);
    }
}
