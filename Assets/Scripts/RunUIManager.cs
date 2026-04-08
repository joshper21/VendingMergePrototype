using UnityEngine;
using TMPro;

public class RunUIManager : MonoBehaviour
{
    [Header("Result Overlay")]
    public GameObject resultPanel;

    [Header("Texts")]
    public TMP_Text titleText;
    public TMP_Text scoreText;
    public TMP_Text objectiveText;
    public TMP_Text creditsText;

    [Header("Refs")]
    public LevelManager levelManager;
    public GameObject vendingPanel;
    public VendingMachineManager vendingMachineManager;

    // Store the last result so we can reopen it after closing vending
    private bool lastWin;
    private int lastScore;
    private int lastClearedTarget;
    private int lastTargetGoal;
    private int lastCreditsEarned;
    private bool hasLastResult = false;

    void Awake()
    {
        if (levelManager == null) levelManager = FindFirstObjectByType<LevelManager>();

        if (resultPanel != null) resultPanel.SetActive(false);
        if (vendingPanel != null) vendingPanel.SetActive(false);
    }

    public void ShowResult(bool win, int score, int clearedTarget, int targetGoal, int creditsEarned)
    {
        // Save result data
        lastWin = win;
        lastScore = score;
        lastClearedTarget = clearedTarget;
        lastTargetGoal = targetGoal;
        lastCreditsEarned = creditsEarned;
        hasLastResult = true;

        if (resultPanel != null) resultPanel.SetActive(true);

        if (titleText != null) titleText.text = win ? "LEVEL COMPLETE" : "OUT OF MOVES";
        if (scoreText != null) scoreText.text = $"Score: {score}";
        if (objectiveText != null) objectiveText.text = $"Objective: {clearedTarget}/{targetGoal}";
        if (creditsText != null) creditsText.text = $"Credits Earned: {creditsEarned}";
    }

    public void Hide()
    {
        if (resultPanel != null) resultPanel.SetActive(false);
    }

    public void RestartLevel()
    {
        Hide();

        if (vendingPanel != null)
            vendingPanel.SetActive(false);

        if (levelManager != null)
            levelManager.RestartCurrentLevel();
    }

    public void NextLevel()
    {
        Hide();

        if (vendingPanel != null)
            vendingPanel.SetActive(false);

        if (levelManager != null)
            levelManager.LoadNextLevel();
    }

    public void OpenVendingPanel()
    {
        Hide();

        if (vendingPanel != null)
            vendingPanel.SetActive(true);

        if (vendingMachineManager != null)
            vendingMachineManager.RefreshUI();
    }

    public void CloseVendingPanel()
    {
        if (vendingPanel != null)
            vendingPanel.SetActive(false);

        // Reopen the last result panel so player can still choose restart/next level
        if (hasLastResult)
        {
            ShowResult(
                lastWin,
                lastScore,
                lastClearedTarget,
                lastTargetGoal,
                lastCreditsEarned
            );
        }
    }
}