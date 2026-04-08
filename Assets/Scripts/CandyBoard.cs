using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class CandyBoard : MonoBehaviour
{
    [Header("Tile Prefab (CandyTile + BoxCollider2D)")]
    public CandyTile tilePrefab;

    [Header("Layout")]
    public float cellSize = 1.1f;
    public Vector2 origin = new Vector2(-2.2f, 3.0f);

    [Header("UI")]
    public TMP_Text scoreText;
    public TMP_Text movesText;
    public TMP_Text objectiveText;
    public TMP_Text targetText;

    [Header("Timing")]
    public float swapTime = 0.08f;
    public float dropTimePerCell = 0.05f;

    [Header("Demo Safety (we can disable later for softlock gameplay)")]
    public bool autoReshuffleIfNoMoves = true;

    public int score { get; private set; }
    public int movesRemaining { get; private set; }
    public int targetGoal { get; private set; }
    public int targetCleared { get; private set; }
    public int targetType { get; private set; }

    public int width { get; private set; } = 5;
    public int height { get; private set; } = 6;
    public int typeCount { get; private set; } = 5;

    [Tooltip("Set at least typeCount colors here (index = type)")]
    public Color[] typeColors;

    float[] spawnWeights;
    int baseMovesForLevel;

    CandyTile[,] grid;
    bool busy;
    bool runOver;

    public System.Action<bool> OnRunEnded;

    public bool IsBusy() => busy || runOver;

    public void ApplyLevel(LevelConfig lvl)
    {
        lvl.ValidateOrAutoFix();

        width = lvl.width;
        height = lvl.height;
        typeCount = lvl.typeCount;

        baseMovesForLevel = lvl.moves;

        targetType = lvl.targetType;
        targetGoal = lvl.targetCount;

        spawnWeights = (float[])lvl.spawnWeights.Clone();

        EnsureGrid();
    }

    void EnsureGrid()
    {
        if (grid == null || grid.GetLength(0) != width || grid.GetLength(1) != height)
            grid = new CandyTile[width, height];
    }

    public void StartNewRun()
    {
        StopAllCoroutines();
        EnsureGrid();

        runOver = false;
        busy = false;

        // Apply equipped character move bonus here
        int bonusMoves = 0;
        if (AbilityManager.Instance != null)
            bonusMoves = AbilityManager.Instance.bonusMoves;

        movesRemaining = baseMovesForLevel + bonusMoves;

        // Destroy existing tiles
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            if (grid[x, y] != null) Destroy(grid[x, y].gameObject);
            grid[x, y] = null;
        }

        score = 0;
        targetCleared = 0;

        GenerateBoard_NoStartingMatches();
        UpdateUI();

        StartCoroutine(ClearAnyStartingMatchesAndEnsureMove());
    }

    Vector3 GridToWorld(int x, int y)
        => new Vector3(origin.x + x * cellSize, origin.y - y * cellSize, 0f);

    string GetColorName(int type)
    {
        switch (type)
        {
            case 0: return "Red";
            case 1: return "Blue";
            case 2: return "Green";
            case 3: return "Yellow";
            case 4: return "Purple";
            default: return $"Type {type}";
        }
    }

    void UpdateUI()
    {
        if (scoreText != null) scoreText.text = $"Score: {score}";
        if (movesText != null) movesText.text = $"Moves: {movesRemaining}";
        if (objectiveText != null) objectiveText.text = $"Clear: {targetCleared}/{targetGoal}";
        if (targetText != null) targetText.text = $"Target: {GetColorName(targetType)}";
    }

    // ---------- Spawning / Difficulty ----------
    int RandomTypeWeighted()
    {
        if (spawnWeights == null || spawnWeights.Length != typeCount)
            return Random.Range(0, typeCount);

        float sum = 0f;
        for (int i = 0; i < typeCount; i++) sum += Mathf.Max(0f, spawnWeights[i]);
        if (sum <= 0f) return Random.Range(0, typeCount);

        float roll = Random.value * sum;
        float acc = 0f;

        for (int i = 0; i < typeCount; i++)
        {
            acc += Mathf.Max(0f, spawnWeights[i]);
            if (roll <= acc) return i;
        }

        return typeCount - 1;
    }

    int RandomTypeWeightedAvoidingImmediateMatch(int x, int y)
    {
        int tries = 0;
        while (tries++ < 60)
        {
            int t = RandomTypeWeighted();

            if (x >= 2 && grid[x - 1, y] != null && grid[x - 2, y] != null)
                if (grid[x - 1, y].type == t && grid[x - 2, y].type == t) continue;

            if (y >= 2 && grid[x, y - 1] != null && grid[x, y - 2] != null)
                if (grid[x, y - 1].type == t && grid[x, y - 2].type == t) continue;

            return t;
        }
        return RandomTypeWeighted();
    }

    void GenerateBoard_NoStartingMatches()
    {
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            int t = RandomTypeWeightedAvoidingImmediateMatch(x, y);
            SpawnTile(x, y, t);
        }
    }

    void SpawnTile(int x, int y, int type)
    {
        var tile = Instantiate(tilePrefab, GridToWorld(x, y), Quaternion.identity, transform);
        tile.SetGridPos(x, y);

        Color col = (typeColors != null && typeColors.Length > type) ? typeColors[type] : Color.white;
        tile.SetType(type, col);

        grid[x, y] = tile;
    }

    // ---------- Input helpers ----------
    public CandyTile GetTileAtWorld(Vector2 worldPos)
    {
        Collider2D hit = Physics2D.OverlapPoint(worldPos);
        if (hit == null) return null;
        return hit.GetComponent<CandyTile>();
    }

    public bool AreAdjacent(CandyTile a, CandyTile b)
    {
        if (a == null || b == null) return false;
        int dx = Mathf.Abs(a.x - b.x);
        int dy = Mathf.Abs(a.y - b.y);
        return (dx + dy) == 1;
    }

    public void TrySwap(CandyTile a, CandyTile b)
    {
        if (IsBusy()) return;
        if (!AreAdjacent(a, b)) return;
        StartCoroutine(SwapRoutine(a, b));
    }

    // ---------- Gameplay ----------
    IEnumerator SwapRoutine(CandyTile a, CandyTile b)
    {
        busy = true;

        yield return AnimateSwap(a, b);

        var matches = FindAllMatches();
        if (matches.Count == 0)
        {
            yield return AnimateSwap(a, b);
            busy = false;
            yield break;
        }

        movesRemaining--;
        UpdateUI();

        while (true)
        {
            matches = FindAllMatches();
            if (matches.Count == 0) break;

            ClearMatches(matches);
            yield return DropTilesDown();
            yield return RefillEmpty();
            yield return null;

            if (targetCleared >= targetGoal)
            {
                EndRun(true);
                yield break;
            }
        }

        if (autoReshuffleIfNoMoves)
            yield return EnsureBoardHasMove();

        if (movesRemaining <= 0)
        {
            EndRun(false);
            yield break;
        }

        busy = false;
    }

    void EndRun(bool win)
    {
        runOver = true;
        busy = false;
        OnRunEnded?.Invoke(win);
    }

    IEnumerator AnimateSwap(CandyTile a, CandyTile b)
    {
        SwapInGrid(a, b);

        Vector3 aStart = a.transform.position;
        Vector3 bStart = b.transform.position;

        Vector3 aEnd = GridToWorld(a.x, a.y);
        Vector3 bEnd = GridToWorld(b.x, b.y);

        float t = 0f;
        while (t < swapTime)
        {
            t += Time.deltaTime;
            float u = Mathf.Clamp01(t / swapTime);
            a.transform.position = Vector3.Lerp(aStart, aEnd, u);
            b.transform.position = Vector3.Lerp(bStart, bEnd, u);
            yield return null;
        }

        a.transform.position = aEnd;
        b.transform.position = bEnd;
    }

    void SwapInGrid(CandyTile a, CandyTile b)
    {
        int ax = a.x; int ay = a.y;
        int bx = b.x; int by = b.y;

        grid[ax, ay] = b;
        grid[bx, by] = a;

        a.SetGridPos(bx, by);
        b.SetGridPos(ax, ay);
    }

    // ---------- Match detection ----------
    HashSet<CandyTile> FindAllMatches()
    {
        var matched = new HashSet<CandyTile>();

        // Horizontal
        for (int y = 0; y < height; y++)
        {
            int run = 1;
            for (int x = 1; x < width; x++)
            {
                if (grid[x, y] != null && grid[x - 1, y] != null && grid[x, y].type == grid[x - 1, y].type)
                    run++;
                else
                {
                    if (run >= 3) AddRunH(matched, x - run, y, run);
                    run = 1;
                }
            }
            if (run >= 3) AddRunH(matched, width - run, y, run);
        }

        // Vertical
        for (int x = 0; x < width; x++)
        {
            int run = 1;
            for (int y = 1; y < height; y++)
            {
                if (grid[x, y] != null && grid[x, y - 1] != null && grid[x, y].type == grid[x, y - 1].type)
                    run++;
                else
                {
                    if (run >= 3) AddRunV(matched, x, y - run, run);
                    run = 1;
                }
            }
            if (run >= 3) AddRunV(matched, x, height - run, run);
        }

        return matched;
    }

    void AddRunH(HashSet<CandyTile> set, int startX, int y, int length)
    {
        for (int i = 0; i < length; i++)
            if (grid[startX + i, y] != null) set.Add(grid[startX + i, y]);
    }

    void AddRunV(HashSet<CandyTile> set, int x, int startY, int length)
    {
        for (int i = 0; i < length; i++)
            if (grid[x, startY + i] != null) set.Add(grid[x, startY + i]);
    }

    void ClearMatches(HashSet<CandyTile> matches)
    {
        int extraObjective = 0;
        int scoreBonus = 0;

        if (AbilityManager.Instance != null)
        {
            extraObjective = AbilityManager.Instance.extraObjective;
            scoreBonus = AbilityManager.Instance.scoreBonus;
        }

        foreach (var t in matches)
        {
            if (t == null) continue;

            if (t.type == targetType)
                targetCleared += 1 + extraObjective;

            grid[t.x, t.y] = null;
            Destroy(t.gameObject);

            score += 10 + scoreBonus;
        }

        UpdateUI();
    }

    IEnumerator DropTilesDown()
    {
        for (int x = 0; x < width; x++)
        {
            int writeY = height - 1;
            for (int y = height - 1; y >= 0; y--)
            {
                if (grid[x, y] != null)
                {
                    if (y != writeY)
                    {
                        CandyTile tile = grid[x, y];
                        grid[x, writeY] = tile;
                        grid[x, y] = null;

                        tile.SetGridPos(x, writeY);
                        yield return AnimateMove(tile.transform, GridToWorld(x, writeY));
                    }
                    writeY--;
                }
            }
        }
    }

    IEnumerator RefillEmpty()
    {
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            if (grid[x, y] != null) continue;

            int t = RandomTypeWeighted();

            var tile = Instantiate(tilePrefab, GridToWorld(x, -2), Quaternion.identity, transform);
            tile.SetGridPos(x, y);

            Color col = (typeColors != null && typeColors.Length > t) ? typeColors[t] : Color.white;
            tile.SetType(t, col);

            grid[x, y] = tile;
            yield return AnimateMove(tile.transform, GridToWorld(x, y));
        }
    }

    IEnumerator AnimateMove(Transform tr, Vector3 target)
    {
        Vector3 start = tr.position;
        float dist = Vector3.Distance(start, target);
        float dur = Mathf.Max(0.02f, dist * dropTimePerCell);

        float t = 0f;
        while (t < dur)
        {
            t += Time.deltaTime;
            float u = Mathf.Clamp01(t / dur);
            tr.position = Vector3.Lerp(start, target, u);
            yield return null;
        }
        tr.position = target;
    }

    // ---------- Demo safety: ensure move ----------
    bool HasAnyPossibleMove()
    {
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            CandyTile a = grid[x, y];
            if (a == null) continue;

            if (x + 1 < width && grid[x + 1, y] != null)
                if (WouldSwapCreateMatch(a, grid[x + 1, y])) return true;

            if (y + 1 < height && grid[x, y + 1] != null)
                if (WouldSwapCreateMatch(a, grid[x, y + 1])) return true;
        }
        return false;
    }

    bool WouldSwapCreateMatch(CandyTile a, CandyTile b)
    {
        int ta = a.type; int tb = b.type;
        a.type = tb; b.type = ta;

        bool match = IsTileInMatch(a.x, a.y) || IsTileInMatch(b.x, b.y);

        a.type = ta; b.type = tb;
        return match;
    }

    bool IsTileInMatch(int x, int y)
    {
        CandyTile t = grid[x, y];
        if (t == null) return false;
        int type = t.type;

        int count = 1;
        int lx = x - 1;
        while (lx >= 0 && grid[lx, y] != null && grid[lx, y].type == type) { count++; lx--; }
        int rx = x + 1;
        while (rx < width && grid[rx, y] != null && grid[rx, y].type == type) { count++; rx++; }
        if (count >= 3) return true;

        count = 1;
        int uy = y - 1;
        while (uy >= 0 && grid[x, uy] != null && grid[x, uy].type == type) { count++; uy--; }
        int dy = y + 1;
        while (dy < height && grid[x, dy] != null && grid[x, dy].type == type) { count++; dy++; }
        return count >= 3;
    }

    IEnumerator EnsureBoardHasMove()
    {
        int safety = 0;
        while (!HasAnyPossibleMove() && safety++ < 30)
        {
            ReshuffleTypes();
            yield return null;

            var matches = FindAllMatches();
            if (matches.Count > 0)
            {
                ClearMatches(matches);
                yield return DropTilesDown();
                yield return RefillEmpty();
            }
        }
    }

    void ReshuffleTypes()
    {
        List<int> types = new List<int>();
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
            if (grid[x, y] != null) types.Add(grid[x, y].type);

        for (int i = 0; i < types.Count; i++)
        {
            int j = Random.Range(i, types.Count);
            (types[i], types[j]) = (types[j], types[i]);
        }

        int idx = 0;
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            var tile = grid[x, y];
            if (tile == null) continue;

            int newType = types[idx++];
            tile.type = newType;

            Color col = (typeColors != null && typeColors.Length > newType) ? typeColors[newType] : Color.white;
            tile.SetType(newType, col);
        }
    }

    IEnumerator ClearAnyStartingMatchesAndEnsureMove()
    {
        int safety = 0;
        while (safety++ < 20)
        {
            var matches = FindAllMatches();
            if (matches.Count == 0) break;

            ClearMatches(matches);
            yield return DropTilesDown();
            yield return RefillEmpty();
        }

        if (autoReshuffleIfNoMoves)
            yield return EnsureBoardHasMove();
    }
}