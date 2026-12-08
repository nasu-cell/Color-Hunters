using System.Collections.Generic;
using UnityEngine;
using static PlayerController;

// 自分が置いた地雷を管理する(地雷を置いた人のPCでだけ使われる)
public class PlayerMineController : MonoBehaviour
{
    [SerializeField] private int maxMineCount;
    private Queue<PaintMine> mines = new Queue<PaintMine>();
    public void AddMine(PaintMine mine)
    {
        mines.Enqueue(mine);
        if (mines.Count > maxMineCount)
        {
            PaintMine destroyMine = mines.Dequeue();
            //【変更】Destroy → Runner.Despawn(全員の画面から消す)
            destroyMine.Runner.Despawn(destroyMine.Object);
            //Destroy(destroyMine.gameObject);
        }
    }
    public void RemoveMine(PaintMine mine)
    {
        Queue<PaintMine> newMines = new Queue<PaintMine>();

        foreach (PaintMine currentMine in mines)
        {
            if (currentMine != mine)
            {
                newMines.Enqueue(currentMine);
            }
        }

        mines = newMines;
    }
}
