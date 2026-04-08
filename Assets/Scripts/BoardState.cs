using System;
using UnityEngine;

public enum SwipeDir { Left, Right, Up, Down }

public class BoardState : MonoBehaviour
{
    [Header("Board Size")]
    public int columns = 5;
    public int rows = 6;

    [Header("Spawn Settings")]
    [Range(0f, 1f)] public float tier2Chance = 0.12f;
    public int startingTiles = 10;

    public int[,] Grid { get; private set; }
    public int Score { get; private set; }

    public event Action OnGridChanged;
    public event Action OnGameOver;

    void Awake()
    {
        Grid = new int[columns, rows];
    }

    void Start()
    {
        NewGame();
    }

    public void NewGame()
    {
        Array.Clear(Grid, 0, Grid.Length);
        Score = 0;

        // Spawn starting pairs to guarantee merges
        for (int i = 0; i < startingTiles / 2; i++)
        {
            SpawnSpecificTier(1);
            SpawnSpecificTier(1);
        }

        if (startingTiles % 2 == 1)
            SpawnRandom();

        OnGridChanged?.Invoke();
    }

    public bool TrySwipe(SwipeDir dir)
    {
        bool changed = ApplyMove(dir, out int gained);
        if (!changed) return false;

        Score += gained;
        SpawnRandom();

        OnGridChanged?.Invoke();

        if (!HasAnyValidMerge())
            OnGameOver?.Invoke();

        return true;
    }

    bool ApplyMove(SwipeDir dir, out int scoreGained)
    {
        scoreGained = 0;
        bool anyChanged = false;

        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < columns; c++)
            {
                // Handled below
            }
        }

        if (dir == SwipeDir.Left || dir == SwipeDir.Right)
        {
            for (int r = 0; r < rows; r++)
            {
                int[] line = new int[columns];
                for (int c = 0; c < columns; c++)
                    line[c] = Grid[c, r];

                bool reversed = dir == SwipeDir.Right;
                int[] newLine = ResolveLine(line, reversed, out int lineScore, out bool changedLine);

                if (changedLine) anyChanged = true;
                scoreGained += lineScore;

                for (int c = 0; c < columns; c++)
                    Grid[c, r] = newLine[c];
            }
        }
        else
        {
            for (int c = 0; c < columns; c++)
            {
                int[] line = new int[rows];
                for (int r = 0; r < rows; r++)
                    line[r] = Grid[c, r];

                bool reversed = dir == SwipeDir.Down;
                int[] newLine = ResolveLine(line, reversed, out int lineScore, out bool changedLine);

                if (changedLine) anyChanged = true;
                scoreGained += lineScore;

                for (int r = 0; r < rows; r++)
                    Grid[c, r] = newLine[r];
            }
        }

        return anyChanged;
    }

    int[] ResolveLine(int[] line, bool reverse, out int scoreGained, out bool changed)
    {
        scoreGained = 0;
        changed = false;

        int len = line.Length;
        int[] work = new int[len];
        Array.Copy(line, work, len);

        if (reverse) Array.Reverse(work);

        // Compress
        int[] compact = new int[len];
        int w = 0;
        for (int i = 0; i < len; i++)
            if (work[i] != 0)
                compact[w++] = work[i];

        // Merge
        int[] merged = new int[len];
        int write = 0;
        int iPtr = 0;

        while (iPtr < len)
        {
            if (compact[iPtr] == 0) break;

            if (iPtr + 1 < len && compact[iPtr] == compact[iPtr + 1])
            {
                int newTier = compact[iPtr] + 1;
                merged[write++] = newTier;
                scoreGained += ScoreForTier(newTier);
                iPtr += 2;
                changed = true;
            }
            else
            {
                merged[write++] = compact[iPtr];
                iPtr++;
            }
        }

        if (reverse) Array.Reverse(merged);

        for (int i = 0; i < len; i++)
            if (merged[i] != line[i])
                changed = true;

        return merged;
    }

    int ScoreForTier(int tier)
    {
        int[] curve = { 0, 0, 10, 25, 60, 150, 400, 900, 2000, 4500 };
        if (tier < curve.Length) return curve[tier];
        return 4500 + (tier - 9) * 2500;
    }

    void SpawnRandom()
    {
        SpawnSpecificTier(UnityEngine.Random.value < tier2Chance ? 2 : 1);
    }

    void SpawnSpecificTier(int tier)
    {
        int empty = 0;
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < columns; c++)
                if (Grid[c, r] == 0)
                    empty++;

        if (empty == 0) return;

        int pick = UnityEngine.Random.Range(0, empty);

        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < columns; c++)
            {
                if (Grid[c, r] != 0) continue;
                if (pick == 0)
                {
                    Grid[c, r] = tier;
                    return;
                }
                pick--;
            }
        }
    }

    bool HasAnyValidMerge()
    {
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < columns; c++)
            {
                int t = Grid[c, r];
                if (t == 0) continue;

                if (c + 1 < columns && Grid[c + 1, r] == t) return true;
                if (r + 1 < rows && Grid[c, r + 1] == t) return true;
            }
        }
        return false;
    }
}
