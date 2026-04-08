using UnityEngine;

public class GameDataManager : MonoBehaviour
{
    public static GameDataManager Instance { get; private set; }

    public PlayerProfile profile = new PlayerProfile();

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void AddCredits(int amount)
    {
        profile.credits += amount;
    }

    public bool SpendCredits(int amount)
    {
        if (profile.credits < amount) return false;
        profile.credits -= amount;
        return true;
    }

    public void AddBall(BallData ball)
    {
        profile.AddBall(ball);
    }

    public void EquipBall(int slotIndex, string ballId)
    {
        if (slotIndex < 0 || slotIndex >= profile.equippedBallIds.Length) return;
        profile.equippedBallIds[slotIndex] = ballId;
    }
}