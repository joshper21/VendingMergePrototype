using System;
using System.Collections.Generic;

[Serializable]
public class PlayerProfile
{
    public int credits = 0;

    public List<BallData> inventory = new List<BallData>();

    public string[] equippedBallIds = new string[3];

    public MapProgressData mapProgress = new MapProgressData();

    public void AddBall(BallData ball)
    {
        inventory.Add(ball);
    }
}