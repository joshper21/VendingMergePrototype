using System;
using System.Collections.Generic;

[Serializable]
public class MapProgressData
{
    public List<int> unlockedLevelIndices = new List<int>() { 0 };
    public List<int> completedLevelIndices = new List<int>();

    public bool IsUnlocked(int levelIndex)
    {
        return unlockedLevelIndices.Contains(levelIndex);
    }

    public bool IsCompleted(int levelIndex)
    {
        return completedLevelIndices.Contains(levelIndex);
    }

    public void Unlock(int levelIndex)
    {
        if (!unlockedLevelIndices.Contains(levelIndex))
            unlockedLevelIndices.Add(levelIndex);
    }

    public void Complete(int levelIndex)
    {
        if (!completedLevelIndices.Contains(levelIndex))
            completedLevelIndices.Add(levelIndex);
    }
}