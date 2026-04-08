using UnityEngine;
using UnityEngine.InputSystem;

public class SwipeOrClickInput : MonoBehaviour
{
    public CandyBoard board;
    public Camera cam;

    private CandyTile selected;

    void Awake()
    {
        if (board == null) board = FindFirstObjectByType<CandyBoard>();
        if (cam == null) cam = Camera.main;
    }

    void Update()
    {
        if (board == null || cam == null) return;
        if (board.IsBusy()) return;

        bool pressed =
            (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) ||
            (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame);

        if (!pressed) return;

        Vector2 screenPos =
            Mouse.current != null ? Mouse.current.position.ReadValue()
            : Touchscreen.current.primaryTouch.position.ReadValue();

        Vector3 world = cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, 0f));
        CandyTile tile = board.GetTileAtWorld(world);

        if (tile == null) return;

        if (selected == null)
        {
            selected = tile;
            selected.transform.localScale = Vector3.one * 1.1f; // highlight
        }
        else
        {
            selected.transform.localScale = Vector3.one;

            if (tile != selected && board.AreAdjacent(selected, tile))
                board.TrySwap(selected, tile);

            selected = null;
        }
    }
}
