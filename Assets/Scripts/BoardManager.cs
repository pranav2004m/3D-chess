using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BoardManager : MonoBehaviour
{
    public static BoardManager Instance { get; set; }
    private bool[,] allowedMoves { get; set; }

    private const float TILE_SIZE = 1.0f;
    private const float TILE_OFFSET = 0.5f;

    private int selectionX = -1;
    private int selectionY = -1;

    public List<GameObject> chessmanPrefabs;
    private List<GameObject> activeChessman;

    private Quaternion whiteOrientation = Quaternion.Euler(0, 270, 0);
    private Quaternion blackOrientation = Quaternion.Euler(0, 90, 0);

    public Chessman[,] Chessmans { get; set; }
    private Chessman selectedChessman;

    public bool isWhiteTurn = true;

    // When true, input and automated moves should be ignored until reset finishes
    public bool isGameOver = false;

    private Material previousMat;
    public Material selectedMat;

    public int[] EnPassantMove { set; get; }

    // Use this for initialization
    void Start()
    {
        Instance = this;
        SpawnAllChessmans();
        EnPassantMove = new int[2] { -1, -1 };
    }

    // Update is called once per frame
    void Update()
    {
        if (isGameOver) return;
        UpdateSelection();

        if (Input.GetMouseButtonDown(0))
        {
            if (selectionX >= 0 && selectionY >= 0)
            {
                if (selectedChessman == null)
                {
                    // Select the chessman
                    SelectChessman(selectionX, selectionY);
                }
                else
                {
                    // Move the chessman
                    MoveChessman(selectionX, selectionY);
                }
            }
        }

        if (Input.GetKey("escape"))
            Application.Quit();
    }

    public void SelectChessman(int x, int y)
    {
        if (isGameOver) return;
        if (Chessmans[x, y] == null) return;

        if (Chessmans[x, y].isWhite != isWhiteTurn) return;

        bool hasAtLeastOneMove = false;

        // get pseudo-legal moves and filter out those that would leave king in check
        allowedMoves = Chessmans[x, y].PossibleMoves();
        for (int i = 0; i < 8; i++)
        {
            for (int j = 0; j < 8; j++)
            {
                if (allowedMoves[i, j])
                {
                    // filter out moves that expose own king to check
                    if (WillKingBeInCheckAfterMove(x, y, i, j))
                    {
                        allowedMoves[i, j] = false;
                        continue;
                    }

                    hasAtLeastOneMove = true;
                    // break out early
                    i = 8;
                    break;
                }
            }
        }

        if (!hasAtLeastOneMove)
            return;

        selectedChessman = Chessmans[x, y];
        previousMat = selectedChessman.GetComponent<MeshRenderer>().material;
        selectedMat.mainTexture = previousMat.mainTexture;
        selectedChessman.GetComponent<MeshRenderer>().material = selectedMat;

        BoardHighlights.Instance.HighLightAllowedMoves(allowedMoves);
    }

    public bool CanMove(int fromX, int fromY, int toX, int toY)
    {
        if (fromX < 0 || fromX > 7 || fromY < 0 || fromY > 7) return false;
        if (toX < 0 || toX > 7 || toY < 0 || toY > 7) return false;
        Chessman cm = Chessmans[fromX, fromY];
        if (cm == null) return false;
        bool[,] moves = cm.PossibleMoves();
        if (!moves[toX, toY]) return false;
        // ensure move doesn't leave own king in check
        return !WillKingBeInCheckAfterMove(fromX, fromY, toX, toY);
    }

    // Is the king of the given color in check right now?
    private bool IsKingInCheck(bool isWhite)
    {
        // find king
        int kingX = -1, kingY = -1;
        for (int x = 0; x < 8; x++)
        {
            for (int y = 0; y < 8; y++)
            {
                Chessman c = Chessmans[x, y];
                if (c != null && c.GetType() == typeof(King) && c.isWhite == isWhite)
                {
                    kingX = x; kingY = y; break;
                }
            }
            if (kingX != -1) break;
        }

        if (kingX == -1) return true; // no king found -> treat as in check

        // check opponent moves
        for (int x = 0; x < 8; x++)
        {
            for (int y = 0; y < 8; y++)
            {
                Chessman c = Chessmans[x, y];
                if (c == null || c.isWhite == isWhite) continue;
                bool[,] pm = c.PossibleMoves();
                if (pm[kingX, kingY]) return true;
            }
        }

        return false;
    }

    // Simulate moving a piece and determine whether that leaves the moving side's king in check
    private bool WillKingBeInCheckAfterMove(int fromX, int fromY, int toX, int toY)
    {
        Chessman moving = Chessmans[fromX, fromY];
        if (moving == null) return false;

        Chessman target = Chessmans[toX, toY];

        // save state
        int origFromX = moving.CurrentX;
        int origFromY = moving.CurrentY;
        int[] savedEnPassant = (EnPassantMove != null) ? new int[2] { EnPassantMove[0], EnPassantMove[1] } : new int[2] { -1, -1 };

        // perform simulated move
        Chessmans[fromX, fromY] = null;
        Chessmans[toX, toY] = moving;
        moving.SetPosition(toX, toY);

        // handle en-passant capture simulation
        Chessman epCaptured = null;
        if (moving.GetType() == typeof(Pawn))
        {
            if (toX == savedEnPassant[0] && toY == savedEnPassant[1])
            {
                if (moving.isWhite)
                {
                    epCaptured = Chessmans[toX, toY - 1];
                    Chessmans[toX, toY - 1] = null;
                }
                else
                {
                    epCaptured = Chessmans[toX, toY + 1];
                    Chessmans[toX, toY + 1] = null;
                }
            }
        }

        // Temporarily clear en-passant to avoid affecting PossibleMoves during check detection
        EnPassantMove[0] = -1;
        EnPassantMove[1] = -1;

        bool inCheck = IsKingInCheck(moving.isWhite);

        // revert simulated move
        EnPassantMove[0] = savedEnPassant[0];
        EnPassantMove[1] = savedEnPassant[1];

        // restore captured ep pawn if any
        if (epCaptured != null)
        {
            if (moving.isWhite)
                Chessmans[toX, toY - 1] = epCaptured;
            else
                Chessmans[toX, toY + 1] = epCaptured;
        }

        Chessmans[toX, toY] = target;
        Chessmans[fromX, fromY] = moving;
        moving.SetPosition(origFromX, origFromY);

        return inCheck;
    }

    // Programmatic move method for AI or drag-drop: moves piece from (fromX,fromY) to (x,y)
    public void MoveChessmanFromTo(int fromX, int fromY, int x, int y)
    {
        if (isGameOver) return;
        Chessman selected = Chessmans[fromX, fromY];
        if (selected == null) return;

        // basic legality check
        bool[,] allowed = selected.PossibleMoves();
        if (!allowed[x, y]) return;

        // do not allow moves that leave own king in check
        if (WillKingBeInCheckAfterMove(fromX, fromY, x, y)) return;

        Chessman c = Chessmans[x, y];

        if (c != null && c.isWhite != selected.isWhite)
        {
            if (c.GetType() == typeof(King))
            {
                EndGame();
                return;
            }

            activeChessman.Remove(c.gameObject);
            Destroy(c.gameObject);
        }

        if (x == EnPassantMove[0] && y == EnPassantMove[1])
        {
            if (selected.isWhite)
                c = Chessmans[x, y - 1];
            else
                c = Chessmans[x, y + 1];

            if (c != null)
            {
                activeChessman.Remove(c.gameObject);
                Destroy(c.gameObject);
            }
        }

        EnPassantMove[0] = -1;
        EnPassantMove[1] = -1;

        if (selected.GetType() == typeof(Pawn))
        {
            if (y == 7) // White Promotion
            {
                activeChessman.Remove(selected.gameObject);
                Destroy(selected.gameObject);
                SpawnChessman(1, x, y, true);
                selected = Chessmans[x, y];
            }
            else if (y == 0) // Black Promotion
            {
                activeChessman.Remove(selected.gameObject);
                Destroy(selected.gameObject);
                SpawnChessman(7, x, y, false);
                selected = Chessmans[x, y];
            }

            EnPassantMove[0] = x;
            if (selected.CurrentY == 1 && y == 3)
                EnPassantMove[1] = y - 1;
            else if (selected.CurrentY == 6 && y == 4)
                EnPassantMove[1] = y + 1;
        }

        Chessmans[selected.CurrentX, selected.CurrentY] = null;
        // update position in the logical board first
        selected.SetPosition(x, y);
        Chessmans[x, y] = selected;

        // animate movement on the GameObject
        selected.StartCoroutine(selected.MoveToPosition(GetTileCenter(x, y)));

        isWhiteTurn = !isWhiteTurn;

        // After the move, check for checkmate or stalemate for the side to move
        bool sideToMoveHasAny = HasAnyLegalMove(isWhiteTurn);
        if (!sideToMoveHasAny)
        {
            if (IsKingInCheck(isWhiteTurn))
            {
                string winner = isWhiteTurn ? "Black" : "White";
                ShowMessageAndRestart(winner + " wins by checkmate", 2.2f);
                return;
            }
            else
            {
                ShowMessageAndRestart("Stalemate - draw", 2.2f);
                return;
            }
        }
    }

    // Determine whether the given side has any legal moves
    private bool HasAnyLegalMove(bool isWhite)
    {
        for (int x = 0; x < 8; x++)
        {
            for (int y = 0; y < 8; y++)
            {
                Chessman c = Chessmans[x, y];
                if (c == null || c.isWhite != isWhite) continue;
                bool[,] pm = c.PossibleMoves();
                for (int i = 0; i < 8; i++)
                {
                    for (int j = 0; j < 8; j++)
                    {
                        if (pm[i, j] && !WillKingBeInCheckAfterMove(x, y, i, j))
                            return true;
                    }
                }
            }
        }
        return false;
    }

    // Display a simple on-screen message and restart the board after a short delay
    private void ShowMessageAndRestart(string message, float delay)
    {
        isGameOver = true;
        StartCoroutine(ShowMessageCoroutine(message, delay));
    }

    private IEnumerator ShowMessageCoroutine(string message, float delay)
    {
        // Create a world-space TextMesh in front of the main camera so we don't need UnityEngine.UI
        Camera cam = Camera.main;
        if (cam == null)
        {
            yield return new WaitForSeconds(delay);
            EndGame();
            yield break;
        }

        Vector3 pos = cam.transform.position + cam.transform.forward * 2.0f;

        GameObject textGO = new GameObject("GameMessageText");
        textGO.transform.position = pos;
        textGO.transform.rotation = Quaternion.LookRotation(textGO.transform.position - cam.transform.position);

        TextMesh tm = textGO.AddComponent<TextMesh>();
        tm.text = message;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.characterSize = 0.08f;
        tm.fontSize = 64;
        tm.color = Color.white;

        // Backing quad for readability
        GameObject bg = GameObject.CreatePrimitive(PrimitiveType.Quad);
        bg.name = "MessageBG";
        bg.transform.position = pos - cam.transform.forward * 0.01f;
        bg.transform.rotation = textGO.transform.rotation;

        float width = Mathf.Clamp(message.Length * 0.06f, 1.2f, 6f);
        bg.transform.localScale = new Vector3(width, 0.6f, 1f);

        // Create a simple unlit color material for background (use Sprites/Default as a widely-available fallback)
        Shader bgShader = Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Texture") ?? Shader.Find("Standard");
        Material mat = new Material(bgShader);
        if (mat != null)
            mat.color = new Color(0f, 0f, 0f, 0.6f);
        MeshRenderer mr = bg.GetComponent<MeshRenderer>();
        mr.sharedMaterial = mat;

        // Parent the text to the background so they move together
        textGO.transform.SetParent(bg.transform, true);
        textGO.transform.localPosition = Vector3.zero + Vector3.back * 0.01f;

        yield return new WaitForSeconds(delay);

        Destroy(bg);
        Destroy(textGO);
        EndGame();
    }

    private void MoveChessman(int x, int y)
    {
        if (allowedMoves[x, y])
        {
            int fromX = selectedChessman.CurrentX;
            int fromY = selectedChessman.CurrentY;
            MoveChessmanFromTo(fromX, fromY, x, y);
        }

        selectedChessman.GetComponent<MeshRenderer>().material = previousMat;

        BoardHighlights.Instance.HideHighlights();
        selectedChessman = null;
    }

    private void UpdateSelection()
    {
        if (!Camera.main) return;

        RaycastHit hit;
        if (Physics.Raycast(Camera.main.ScreenPointToRay(Input.mousePosition), out hit, 50.0f, LayerMask.GetMask("ChessPlane")))
        {
            selectionX = (int)hit.point.x;
            selectionY = (int)hit.point.z;
        }
        else
        {
            selectionX = -1;
            selectionY = -1;
        }
    }

    private void SpawnChessman(int index, int x, int y, bool isWhite)
    {
        Vector3 position = GetTileCenter(x, y);
        GameObject go;

        if (isWhite)
        {
            go = Instantiate(chessmanPrefabs[index], position, whiteOrientation) as GameObject;
        }
        else
        {
            go = Instantiate(chessmanPrefabs[index], position, blackOrientation) as GameObject;
        }

        go.transform.SetParent(transform);
        Chessmans[x, y] = go.GetComponent<Chessman>();
        Chessmans[x, y].SetPosition(x, y);
        activeChessman.Add(go);
    }

    public Vector3 GetTileCenter(int x, int y)
    {
        Vector3 origin = Vector3.zero;
        origin.x += (TILE_SIZE * x) + TILE_OFFSET;
        origin.z += (TILE_SIZE * y) + TILE_OFFSET;

        return origin;
    }

    private void SpawnAllChessmans()
    {
        activeChessman = new List<GameObject>();
        Chessmans = new Chessman[8, 8];

        /////// White ///////

        // King
        SpawnChessman(0, 3, 0, true);

        // Queen
        SpawnChessman(1, 4, 0, true);

        // Rooks
        SpawnChessman(2, 0, 0, true);
        SpawnChessman(2, 7, 0, true);

        // Bishops
        SpawnChessman(3, 2, 0, true);
        SpawnChessman(3, 5, 0, true);

        // Knights
        SpawnChessman(4, 1, 0, true);
        SpawnChessman(4, 6, 0, true);

        // Pawns
        for (int i = 0; i < 8; i++)
        {
            SpawnChessman(5, i, 1, true);
        }


        /////// Black ///////

        // King
        SpawnChessman(6, 4, 7, false);

        // Queen
        SpawnChessman(7, 3, 7, false);

        // Rooks
        SpawnChessman(8, 0, 7, false);
        SpawnChessman(8, 7, 7, false);

        // Bishops
        SpawnChessman(9, 2, 7, false);
        SpawnChessman(9, 5, 7, false);

        // Knights
        SpawnChessman(10, 1, 7, false);
        SpawnChessman(10, 6, 7, false);

        // Pawns
        for (int i = 0; i < 8; i++)
        {
            SpawnChessman(11, i, 6, false);
        }
    }

    private void EndGame()
    {
        if (isWhiteTurn)
            Debug.Log("White wins");
        else
            Debug.Log("Black wins");

        foreach (GameObject go in activeChessman)
        {
            Destroy(go);
        }

        isWhiteTurn = true;
        BoardHighlights.Instance.HideHighlights();
        SpawnAllChessmans();

        // End of reset — allow input/moves again
        isGameOver = false;
        Debug.Log("Board reset completed; isGameOver cleared");
    }
}


