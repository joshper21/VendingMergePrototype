using System.Collections.Generic;
using System.Text;
using UnityEngine;
using TMPro;

public class VendingMachineManager : MonoBehaviour
{
    [Header("Cost")]
    public int pullCost = 500;

    [Header("UI")]
    public TMP_Text creditsText;
    public TMP_Text resultText;
    public TMP_Text inventoryText;
    public TMP_Text equippedText;

    [Header("Demo Ball Names By Star")]
    public string[] oneStarNames =
    {
        "Red Pebble",
        "Blue Pebble",
        "Green Pebble"
    };

    public string[] twoStarNames =
    {
        "Amber Orb",
        "Cyan Orb",
        "Violet Orb"
    };

    public string[] threeStarNames =
    {
        "Solar Core",
        "Lunar Core",
        "Bloom Core"
    };

    public string[] fourStarNames =
    {
        "Nova Sphere",
        "Mythic Prism"
    };

    public string[] fiveStarNames =
    {
        "Celestial Heart"
    };

    // Track the most recent pull so equipping is easy
    private BallData latestPulledBall;

    void Start()
    {
        RefreshUI();
    }

    void OnEnable()
    {
        RefreshUI();
    }

    public void RefreshUI()
    {
        if (GameDataManager.Instance == null) return;

        if (creditsText != null)
            creditsText.text = $"Credits: {GameDataManager.Instance.profile.credits}";

        if (inventoryText != null)
            inventoryText.text = BuildInventoryText();

        if (equippedText != null)
            equippedText.text = BuildEquippedText();

        if (resultText != null && latestPulledBall == null)
            resultText.text = "Pull a ball to begin.";
    }

    public void Pull()
    {
        if (GameDataManager.Instance == null)
        {
            Debug.LogError("No GameDataManager found.");
            return;
        }

        bool spent = GameDataManager.Instance.SpendCredits(pullCost);
        if (!spent)
        {
            if (resultText != null)
                resultText.text = "Not enough Credits!";
            RefreshUI();
            return;
        }

        int stars = RollStars();
        BallData ball = GenerateBall(stars);

        GameDataManager.Instance.AddBall(ball);
        latestPulledBall = ball;

        if (resultText != null)
            resultText.text = $"You pulled:\n{ball.displayName}\n{ball.stars}★\n\nChoose a slot to equip it.";

        RefreshUI();
    }

    int RollStars()
    {
        float r = Random.value;

        if (r < 0.45f) return 1;   // 45%
        if (r < 0.75f) return 2;   // 30%
        if (r < 0.92f) return 3;   // 17%
        if (r < 0.99f) return 4;   // 7%
        return 5;                  // 1%
    }

   BallData GenerateBall(int stars)
{
    string id = System.Guid.NewGuid().ToString();

    switch (stars)
    {
        case 1:
            return new BallData(id,
                "Verdan",
                stars,
                CharacterAbilityType.ExtraObjective,
                1,
                "Guardian of growth energy.");

        case 2:
            return new BallData(id,
                "Mira",
                stars,
                CharacterAbilityType.ScoreBonus,
                10,
                "A quiet observer who amplifies score.");

        case 3:
            return new BallData(id,
                "Sol",
                stars,
                CharacterAbilityType.BonusMoves,
                2,
                "Solar spirit who grants extra moves.");

        case 4:
            return new BallData(id,
                "Ruby",
                stars,
                CharacterAbilityType.ExtraObjective,
                2,
                "A fierce flame of crimson power.");

        case 5:
            return new BallData(id,
                "Astra",
                stars,
                CharacterAbilityType.ScoreBonus,
                25,
                "Celestial anomaly with immense energy.");

        default:
            return new BallData(id,
                "Unknown",
                stars,
                CharacterAbilityType.None,
                0,
                "");
    }
}

    string GetRandomNameByStar(int stars)
    {
        switch (stars)
        {
            case 1: return oneStarNames[Random.Range(0, oneStarNames.Length)];
            case 2: return twoStarNames[Random.Range(0, twoStarNames.Length)];
            case 3: return threeStarNames[Random.Range(0, threeStarNames.Length)];
            case 4: return fourStarNames[Random.Range(0, fourStarNames.Length)];
            case 5: return fiveStarNames[Random.Range(0, fiveStarNames.Length)];
            default: return "Unknown Ball";
        }
    }

    public void EquipLatestToSlot0()
    {
        EquipLatestToSlot(0);
    }

    public void EquipLatestToSlot1()
    {
        EquipLatestToSlot(1);
    }

    public void EquipLatestToSlot2()
    {
        EquipLatestToSlot(2);
    }

    void EquipLatestToSlot(int slotIndex)
    {
        if (GameDataManager.Instance == null) return;

        if (latestPulledBall == null)
        {
            if (resultText != null)
                resultText.text = "Pull a ball first.";
            return;
        }

        string[] equipped = GameDataManager.Instance.profile.equippedBallIds;

        // Remove this same ball from any other slot first
        for (int i = 0; i < equipped.Length; i++)
        {
            if (equipped[i] == latestPulledBall.id)
                equipped[i] = null;
        }

        // Equip it into the chosen slot
        GameDataManager.Instance.EquipBall(slotIndex, latestPulledBall.id);

        if (resultText != null)
            resultText.text = $"Equipped:\n{latestPulledBall.displayName}\n{latestPulledBall.stars}★\ninto Slot {slotIndex + 1}";

        RefreshUI();
    }

    string BuildInventoryText()
    {
        if (GameDataManager.Instance == null) return "Inventory:\n(empty)";

        List<BallData> inv = GameDataManager.Instance.profile.inventory;
        if (inv.Count == 0) return "Inventory:\n(empty)";

        StringBuilder sb = new StringBuilder();
        sb.AppendLine("Inventory:");

        int start = Mathf.Max(0, inv.Count - 8);
        for (int i = start; i < inv.Count; i++)
        {
            BallData b = inv[i];
            string marker = (latestPulledBall != null && b.id == latestPulledBall.id) ? "  <LATEST>" : "";
            sb.AppendLine($"{b.displayName} ({b.stars}★){marker}");
        }

        return sb.ToString();
    }

    string BuildEquippedText()
    {
        if (GameDataManager.Instance == null) return "Equipped:\nSlot 1: (empty)\nSlot 2: (empty)\nSlot 3: (empty)";

        StringBuilder sb = new StringBuilder();
        sb.AppendLine("Equipped:");

        for (int i = 0; i < 3; i++)
        {
            string id = GameDataManager.Instance.profile.equippedBallIds[i];
            string label = "(empty)";

            if (!string.IsNullOrEmpty(id))
            {
                BallData found = GameDataManager.Instance.profile.inventory.Find(b => b.id == id);
                if (found != null)
                    label = $"{found.displayName} ({found.stars}★)";
            }

            sb.AppendLine($"Slot {i + 1}: {label}");
        }

        return sb.ToString();
    }
}