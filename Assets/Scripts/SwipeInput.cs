using UnityEngine;
using UnityEngine.InputSystem;

public class SwipeInput : MonoBehaviour
{
    public BoardState state;
    public float minSwipePixels = 60f;

    private Vector2 startPos;
    private bool tracking;

    void Awake()
    {
        if (state == null) state = FindFirstObjectByType<BoardState>();
    }

    void Update()
    {
        if (state == null) return;

        // Mouse (New Input System)
        if (Mouse.current != null)
        {
            if (Mouse.current.leftButton.wasPressedThisFrame)
            {
                tracking = true;
                startPos = Mouse.current.position.ReadValue();
            }
            else if (Mouse.current.leftButton.wasReleasedThisFrame && tracking)
            {
                tracking = false;
                Vector2 endPos = Mouse.current.position.ReadValue();
                HandleSwipe(startPos, endPos);
            }
        }

        // Touch (New Input System)
        if (Touchscreen.current != null)
        {
            var touch = Touchscreen.current.primaryTouch;

            if (touch.press.wasPressedThisFrame)
            {
                tracking = true;
                startPos = touch.position.ReadValue();
            }
            else if (touch.press.wasReleasedThisFrame && tracking)
            {
                tracking = false;
                Vector2 endPos = touch.position.ReadValue();
                HandleSwipe(startPos, endPos);
            }
        }
    }

    void HandleSwipe(Vector2 start, Vector2 end)
    {
        Vector2 delta = end - start;
        if (delta.magnitude < minSwipePixels) return;

        if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
            state.TrySwipe(delta.x > 0 ? SwipeDir.Right : SwipeDir.Left);
        else
            state.TrySwipe(delta.y > 0 ? SwipeDir.Up : SwipeDir.Down);
    }
}
