using System;

[Serializable]
public class BallData
{
    public string id;
    public string displayName;
    public int stars;

    public CharacterAbilityType abilityType;
    public int abilityValue;

    public string lore;

    public BallData(string id, string name, int stars,
        CharacterAbilityType abilityType,
        int abilityValue,
        string lore)
    {
        this.id = id;
        this.displayName = name;
        this.stars = stars;
        this.abilityType = abilityType;
        this.abilityValue = abilityValue;
        this.lore = lore;
    }
}