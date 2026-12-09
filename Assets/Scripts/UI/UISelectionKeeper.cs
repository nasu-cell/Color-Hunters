using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 画面(パネル)に付ける:コントローラーで操作できるように、常に何かが選ばれている状態にする
// ・表示されたら、最初の項目(firstSelected)を選ぶ
// ・マウスで何もないところをクリックするなどして選択が外れたら、直前の項目(なければ最初の項目)を選び直す
//【変更】画面が重なっているとき(メニューなど)は、一番最後に表示された画面だけが選び直しを行う
public class UISelectionKeeper : MonoBehaviour
{
    // 表示中の画面の一覧(最後の要素が一番手前)
    private static readonly List<UISelectionKeeper> activeKeepers = new List<UISelectionKeeper>();

    [SerializeField] private Selectable firstSelected; // 最初に選ぶ項目

    private GameObject lastSelected;

    private bool IsTopMost => activeKeepers.Count > 0 && activeKeepers[activeKeepers.Count - 1] == this;

    private void OnEnable()
    {
        activeKeepers.Remove(this);
        activeKeepers.Add(this); // 一番手前に追加
        lastSelected = null;
        SelectFirst();
    }

    private void OnDisable()
    {
        activeKeepers.Remove(this);
    }

    private void Update()
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null) return;

        GameObject current = eventSystem.currentSelectedGameObject;

        // この画面の中の項目が選ばれていれば、それを覚えておく
        if (current != null && current.activeInHierarchy && current.transform.IsChildOf(transform))
        {
            lastSelected = current;
            return;
        }

        // 一番手前の画面だけが選び直しを行う
        if (!IsTopMost) return;

        // 何も選ばれていない(または選ばれていた項目が消えた)なら、選び直す
        // 【変更】手前の画面になったのに、ほかの画面の項目が選ばれている場合も選び直す
        bool needReselect = current == null || !current.activeInHierarchy || !current.transform.IsChildOf(transform);
        if (needReselect)
        {
            if (lastSelected != null && lastSelected.activeInHierarchy)
            {
                eventSystem.SetSelectedGameObject(lastSelected);
            }
            else
            {
                SelectFirst();
            }
        }
    }

    // 最初の項目を選ぶ(画面を開き直したときなどに、外から呼んでもよい)
    public void SelectFirst()
    {
        if (EventSystem.current == null || firstSelected == null) return;
        if (!firstSelected.gameObject.activeInHierarchy) return;
        EventSystem.current.SetSelectedGameObject(firstSelected.gameObject);
    }

#if UNITY_EDITOR
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        activeKeepers.Clear();
    }
#endif
}
