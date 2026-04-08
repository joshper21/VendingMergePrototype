using UnityEngine;
using System.Collections.Generic;

public class BoardRenderer : MonoBehaviour
{
    public BoardState state;
    public GameObject tilePrefab;

    public float cellSize = 1.1f;
    public Vector2 origin = new Vector2(-2.2f, 3.0f);

    private Dictionary<(int,int), GameObject> tiles = new();

    void OnEnable()
    {
        state.OnGridChanged += Redraw;
    }

    void OnDisable()
    {
        state.OnGridChanged -= Redraw;
    }

    Vector3 CellToWorld(int c, int r)
    {
        return new Vector3(origin.x + c * cellSize,
                           origin.y - r * cellSize,
                           0f);
    }

    void Redraw()
    {
        for (int r = 0; r < state.rows; r++)
        {
            for (int c = 0; c < state.columns; c++)
            {
                int tier = state.Grid[c, r];
                var key = (c,r);

                if (tier == 0)
                {
                    if (tiles.ContainsKey(key))
                    {
                        Destroy(tiles[key]);
                        tiles.Remove(key);
                    }
                    continue;
                }

                if (!tiles.ContainsKey(key))
                {
                    GameObject go = Instantiate(tilePrefab, CellToWorld(c,r), Quaternion.identity, transform);
                    tiles[key] = go;
                }

                tiles[key].transform.position = CellToWorld(c,r);
                ApplyColor(tiles[key], tier);
            }
        }
    }

    void ApplyColor(GameObject go, int tier)
    {
        var sr = go.GetComponent<SpriteRenderer>();
        sr.color = tier switch
        {
            1 => Color.gray,
            2 => Color.green,
            3 => Color.blue,
            4 => Color.magenta,
            5 => Color.yellow,
            _ => Color.red
        };
    }
}
