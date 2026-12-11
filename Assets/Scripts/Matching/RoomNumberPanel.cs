using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 【新規】ルーム番号の入力画面(マッチングシーンの RoomNumberPanel に付ける)
// ・0〜9 のボタンで番号を入れる(スティックでもマウスでも選べる)
// ・「消す」で1文字消す。「ランダム」で番号を自動で入れる
// ・桁数がそろうと「決定」を押せる → MatchingController が接続を始める
// ・画面の切り替えや接続は MatchingController が行う。この画面は番号の入力だけを担当する
public class RoomNumberPanel : MonoBehaviour
{
    [SerializeField] private int digitCount = 4;        // ルーム番号の桁数
    [SerializeField] private TMP_Text numberText;       // 入力中の番号の表示(例:「1 2 _ _」)
    [SerializeField] private Button confirmButton;      // [決定] ボタン(桁数がそろうまで押せない)

    // MatchingController が受け取る通知
    public event Action<string> Confirmed; // 決定した(番号を渡す)
    public event Action Canceled;          // 戻る

    private string number = "";

    public int DigitCount => digitCount;

    // 画面を開くときに呼ぶ(前に入れた番号があれば、それを最初から入れておく)
    public void Open(string initialNumber)
    {
        number = string.IsNullOrEmpty(initialNumber) ? "" : initialNumber;
        if (number.Length > digitCount) number = number.Substring(0, digitCount);
        gameObject.SetActive(true);
        Refresh();
    }

    public void Close()
    {
        gameObject.SetActive(false);
    }

    // ===== ボタンの onClick に設定する =====

    // [0]〜[9] のボタン:onClick の引数(int)に、そのボタンの数字を入れる
    public void OnDigitButton(int digit)
    {
        if (number.Length >= digitCount) return;
        number += Mathf.Clamp(digit, 0, 9).ToString();
        Refresh();
    }

    // [消す] ボタン
    public void OnDeleteButton()
    {
        DeleteOne();
    }

    // [ランダム] ボタン:番号を自動で入れる(相手にこの番号を伝えて、同じ番号を入れてもらう)
    public void OnRandomButton()
    {
        number = "";
        for (int i = 0; i < digitCount; i++)
        {
            number += UnityEngine.Random.Range(0, 10).ToString();
        }
        Refresh();
    }

    // [決定] ボタン
    public void OnConfirmButton()
    {
        if (number.Length != digitCount) return;
        Confirmed?.Invoke(number);
    }

    // [戻る] ボタン
    public void OnBackButton()
    {
        Canceled?.Invoke();
    }

    // 戻るボタン(Cancel)が押されたときに MatchingController から呼ばれる
    // 番号が入っていれば1文字消す。空なら画面を閉じる
    public void HandleCancel()
    {
        if (!DeleteOne())
        {
            Canceled?.Invoke();
        }
    }

    // 1文字消す(消せたら true)
    private bool DeleteOne()
    {
        if (number.Length == 0) return false;
        number = number.Substring(0, number.Length - 1);
        Refresh();
        return true;
    }

    // 表示を更新する(入っていない桁は「_」にする)
    private void Refresh()
    {
        if (numberText != null)
        {
            var parts = new string[digitCount];
            for (int i = 0; i < digitCount; i++)
            {
                parts[i] = i < number.Length ? number[i].ToString() : "_";
            }
            numberText.text = string.Join(" ", parts);
        }
        if (confirmButton != null)
        {
            confirmButton.interactable = number.Length == digitCount;
        }
    }
}
