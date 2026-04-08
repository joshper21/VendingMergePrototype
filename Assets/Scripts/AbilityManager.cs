using System.Collections.Generic;
using UnityEngine;

public class AbilityManager : MonoBehaviour
{
    public static AbilityManager Instance;

    public int bonusMoves;
    public int scoreBonus;
    public int extraObjective;

    void Awake()
    {
        Instance = this;
    }

    public void CalculateAbilities()
    {
        bonusMoves = 0;
        scoreBonus = 0;
        extraObjective = 0;

        var profile = GameDataManager.Instance.profile;

        foreach (string id in profile.equippedBallIds)
        {
            if (string.IsNullOrEmpty(id)) continue;

            BallData ball = profile.inventory.Find(b => b.id == id);
            if (ball == null) continue;

            switch (ball.abilityType)
            {
                case CharacterAbilityType.BonusMoves:
                    bonusMoves += ball.abilityValue;
                    break;

                case CharacterAbilityType.ScoreBonus:
                    scoreBonus += ball.abilityValue;
                    break;

                case CharacterAbilityType.ExtraObjective:
                    extraObjective += ball.abilityValue;
                    break;
            }
        }
    }
}