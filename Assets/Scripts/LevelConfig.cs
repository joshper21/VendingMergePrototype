using UnityEngine;

[CreateAssetMenu(menuName = "Demo/Level Config")]
public class LevelConfig : ScriptableObject
{
    [Header("Board")]
    public int width = 5;
    public int height = 6;
    public int typeCount = 5;

    [Header("Run Rules")]
    public int moves = 25;

    [Header("Objective: Clear X of a specific type/color")]
    [Tooltip("0..typeCount-1 (example: 0=Red)")]
    public int targetType = 0;
    public int targetCount = 20;

    [Header("Difficulty: Spawn Weights (size MUST equal typeCount)")]
    [Tooltip("Higher weight = spawns more. Lower the targetType weight to make objective harder.")]
    public float[] spawnWeights;

    [Header("Rewards")]
    public int creditsOnWin = 1200;
    public int creditsOnLose = 400;

    public void ValidateOrAutoFix()
    {
        width = Mathf.Max(2, width);
        height = Mathf.Max(2, height);
        typeCount = Mathf.Clamp(typeCount, 3, 10);

        moves = Mathf.Max(1, moves);
        targetCount = Mathf.Max(1, targetCount);
        targetType = Mathf.Clamp(targetType, 0, typeCount - 1);

        if (spawnWeights == null || spawnWeights.Length != typeCount)
        {
            spawnWeights = new float[typeCount];
            for (int i = 0; i < typeCount; i++) spawnWeights[i] = 1f;
        }
    }
}