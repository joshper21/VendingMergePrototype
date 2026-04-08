using UnityEngine;
using TMPro;

public class LevelManager : MonoBehaviour
{
    [Header("Levels")]
    public LevelConfig[] levels;
    public int currentLevelIndex = 0;

    [Header("References")]
    public CandyBoard board;
    public RunUIManager ui;
    public WorldMapManager worldMapManager;

    [Header("Credits UI")]
    public TMP_Text creditsText;

    void Awake()
    {
        if (board == null) board = FindFirstObjectByType<CandyBoard>();
        if (ui == null) ui = FindFirstObjectByType<RunUIManager>();
        if (worldMapManager == null) worldMapManager = FindFirstObjectByType<WorldMapManager>();
    }

    void Start()
    {
        if (board != null)
            board.OnRunEnded += HandleRunEnded;

        UpdateCreditsUI();
    }

    void UpdateCreditsUI()
    {
        if (creditsText != null && GameDataManager.Instance != null)
            creditsText.text = $"Credits: {GameDataManager.Instance.profile.credits}";
    }

    public void LoadLevel(int index)
    {
        if (levels == null || levels.Length == 0)
        {
            Debug.LogError("LevelManager: No levels assigned.");
            return;
        }

        currentLevelIndex = Mathf.Clamp(index, 0, levels.Length - 1);

        LevelConfig lvl = levels[currentLevelIndex];
        lvl.ValidateOrAutoFix();

        if (board == null)
        {
            Debug.LogError("LevelManager: board is missing.");
            return;
        }

        if (AbilityManager.Instance != null)
            AbilityManager.Instance.CalculateAbilities();

        board.ApplyLevel(lvl);
        board.StartNewRun();

        UpdateCreditsUI();
    }

    public void RestartCurrentLevel()
    {
        LoadLevel(currentLevelIndex);
    }

    public void LoadNextLevel()
    {
        int next = Mathf.Min(currentLevelIndex + 1, levels.Length - 1);
        LoadLevel(next);
    }

    void HandleRunEnded(bool win)
    {
        LevelConfig lvl = levels[currentLevelIndex];
        int earned = win ? lvl.creditsOnWin : lvl.creditsOnLose;

        if (GameDataManager.Instance != null)
            GameDataManager.Instance.AddCredits(earned);

        UpdateCreditsUI();

        if (win && worldMapManager != null)
            worldMapManager.CompleteLevelAndUnlockNext(currentLevelIndex);

        if (ui != null)
        {
            ui.ShowResult(
                win: win,
                score: board.score,
                clearedTarget: board.targetCleared,
                targetGoal: board.targetGoal,
                creditsEarned: earned
            );
        }
    }
}