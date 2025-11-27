using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AIPlayer : MonoBehaviour
{
    // Whether this AI plays white. Default: false (black)
    public bool isWhiteAI = false;

    // Small thinking delay
    public float moveDelay = 0.6f;

    private bool thinking = false;

    private struct Move
    {
        public int fromX, fromY, toX, toY;
        public Move(int fx, int fy, int tx, int ty)
        {
            fromX = fx; fromY = fy; toX = tx; toY = ty;
        }
    }

    void Update()
    {
        if (BoardManager.Instance == null) return;

        // Don't do anything while the board is in an endgame/reset state
        if (BoardManager.Instance.isGameOver) return;

        if (BoardManager.Instance.isWhiteTurn == isWhiteAI && !thinking)
        {
            StartCoroutine(ThinkAndPlay());
        }
    }

    IEnumerator ThinkAndPlay()
    {
        thinking = true;
        yield return new WaitForSeconds(moveDelay);

        List<Move> moves = new List<Move>();

        Chessman[,] board = BoardManager.Instance.Chessmans;
        for (int x = 0; x < 8; x++)
        {
            for (int y = 0; y < 8; y++)
            {
                Chessman cm = board[x, y];
                if (cm == null) continue;
                if (cm.isWhite != isWhiteAI) continue;

                bool[,] pm = cm.PossibleMoves();
                for (int i = 0; i < 8; i++)
                {
                    for (int j = 0; j < 8; j++)
                    {
                        if (pm[i, j] && BoardManager.Instance.CanMove(x, y, i, j))
                            moves.Add(new Move(x, y, i, j));
                    }
                }
            }
        }

        if (moves.Count == 0)
        {
            thinking = false;
            yield break;
        }

        // Pick a random legal move (placeholder for a smarter algorithm)
        Move pick = moves[Random.Range(0, moves.Count)];

        BoardManager.Instance.MoveChessmanFromTo(pick.fromX, pick.fromY, pick.toX, pick.toY);

        // small post-move delay
        yield return new WaitForSeconds(0.05f);
        thinking = false;
    }
}
