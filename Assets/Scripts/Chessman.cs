using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public abstract class Chessman : MonoBehaviour
{

    public int CurrentX { set; get; }
    public int CurrentY { set; get; }

    public bool isWhite;

    public void SetPosition(int x, int y)
    {
        CurrentX = x;
        CurrentY = y;
    }

    // Smooth movement to a target world position
    public float moveDuration = 0.18f;

    public System.Collections.IEnumerator MoveToPosition(Vector3 target)
    {
        Vector3 start = transform.position;
        float elapsed = 0f;
        while (elapsed < moveDuration)
        {
            transform.position = Vector3.Lerp(start, target, elapsed / moveDuration);
            elapsed += Time.deltaTime;
            yield return null;
        }
        transform.position = target;
    }

    // Drag and drop support. Requires a physics collider on piece and the board plane to use raycasts.
    private bool dragging = false;
    private Vector3 dragOffset;

    private void OnMouseDown()
    {
        if (BoardManager.Instance == null) return;
        // Only allow dragging when it's this piece's side to move
        if (isWhite != BoardManager.Instance.isWhiteTurn) return;

        // Programmatically select this piece (shows highlights)
        BoardManager.Instance.SelectChessman(CurrentX, CurrentY);

        dragging = true;
        // compute offset so piece doesn't snap under cursor
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;
        if (Physics.Raycast(ray, out hit, 50.0f, LayerMask.GetMask("ChessPlane")))
        {
            dragOffset = transform.position - hit.point;
            transform.position = hit.point + dragOffset + Vector3.up * 0.2f;
        }
    }

    private void OnMouseDrag()
    {
        if (!dragging) return;
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;
        if (Physics.Raycast(ray, out hit, 50.0f, LayerMask.GetMask("ChessPlane")))
        {
            transform.position = hit.point + dragOffset + Vector3.up * 0.2f;
        }
    }

    private void OnMouseUp()
    {
        if (!dragging) return;
        dragging = false;

        if (BoardManager.Instance == null) return;

        // Raycast to board to detect target tile
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;
        if (Physics.Raycast(ray, out hit, 50.0f, LayerMask.GetMask("ChessPlane")))
        {
            int x = (int)hit.point.x;
            int y = (int)hit.point.z;

            if (BoardManager.Instance.CanMove(CurrentX, CurrentY, x, y))
            {
                BoardManager.Instance.MoveChessmanFromTo(CurrentX, CurrentY, x, y);
                return;
            }
        }

        // Not a legal move or no hit: return to original square smoothly
        StartCoroutine(MoveToPosition(BoardManager.Instance.GetTileCenter(CurrentX, CurrentY)));
    }

    public virtual bool[,] PossibleMoves()
    {
        return new bool[8, 8];
    }

    public bool Move(int x, int y, ref bool[,] r)
    {
        if (x >= 0 && x < 8 && y >= 0 && y < 8)
        {
            Chessman c = BoardManager.Instance.Chessmans[x, y];
            if (c == null)
                r[x, y] = true;
            else
            {
                if (isWhite != c.isWhite)
                    r[x, y] = true;
                return true;
            }
        }
        return false;
    }
}
