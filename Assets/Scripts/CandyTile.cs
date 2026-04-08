using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(BoxCollider2D))]
public class CandyTile : MonoBehaviour
{
    public int type;      // 0..typeCount-1
    public int x, y;      // grid position

    private SpriteRenderer _sr;

    void Awake()
    {
        _sr = GetComponent<SpriteRenderer>();
    }

    public void SetType(int newType, Color color)
    {
        type = newType;
        if (_sr != null) _sr.color = color;
    }

    public void SetGridPos(int gx, int gy)
    {
        x = gx; y = gy;
        name = $"Tile_{x}_{y}";
    }
}
