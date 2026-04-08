using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class MapNodeUI : MonoBehaviour
{
    public int levelIndex;
    public Button button;
    public TMP_Text labelText;
    public Image iconImage;

    [Header("Colors")]
    public Color lockedColor = Color.gray;
    public Color unlockedColor = Color.white;
    public Color completedColor = Color.green;

    private WorldMapManager mapManager;

    void Awake()
    {
        if (button == null) button = GetComponent<Button>();
        mapManager = FindFirstObjectByType<WorldMapManager>();

        if (button != null)
            button.onClick.AddListener(OnClicked);
    }

    public void Refresh(bool unlocked, bool completed)
    {
        if (labelText != null)
            labelText.text = $"Level {levelIndex + 1}";

        if (button != null)
            button.interactable = unlocked;

        if (iconImage != null)
        {
            if (completed) iconImage.color = completedColor;
            else if (unlocked) iconImage.color = unlockedColor;
            else iconImage.color = lockedColor;
        }
    }

    void OnClicked()
    {
        if (mapManager != null)
            mapManager.SelectLevel(levelIndex);
    }
}