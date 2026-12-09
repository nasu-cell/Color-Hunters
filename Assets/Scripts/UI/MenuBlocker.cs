using UnityEngine;

// 各シーンの Canvas に付ける:メニューが開いている間は、この Canvas のボタンを操作できなくする
// (スティックで後ろの画面のボタンに選択が移ったり、クリックできたりするのを防ぐ)
[RequireComponent(typeof(CanvasGroup))]
public class MenuBlocker : MonoBehaviour
{
    private CanvasGroup canvasGroup;

    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
    }

    private void Update()
    {
        bool blocked = MenuController.IsOpen;
        canvasGroup.interactable = !blocked;
        canvasGroup.blocksRaycasts = !blocked;
    }
}
