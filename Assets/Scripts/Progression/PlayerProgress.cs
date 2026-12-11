using System;
using UnityEngine;

internal sealed class PlayerProgress
{
    private static readonly int[] ExperienceByLevel = { 3, 10, 50, 100, 1000, 2000, 10000, 50000 };

    internal int Money { get; private set; }
    internal int Level { get; private set; }
    internal int Experience { get; private set; }
    internal int RequiredExperience => ExperienceByLevel[Math.Min(Level, ExperienceByLevel.Length - 1)];

    internal event Action<int> MoneyChanged;
    internal event Action<int, int> ExperienceChanged;
    internal event Action<int> LevelGained;

    internal void SetMoney(int amount)
    {
        Money = Mathf.Max(0, amount);
        MoneyChanged?.Invoke(Money);
    }

    internal void AddMoney(int amount) => SetMoney(Money + amount);

    internal bool TrySpendMoney(int amount)
    {
        if (amount < 0 || amount > Money)
            return false;

        SetMoney(Money - amount);
        return true;
    }

    internal void AddExperience(int amount)
    {
        if (amount < 0)
            return;

        Experience += amount;
        if (Level < ExperienceByLevel.Length && Experience >= RequiredExperience)
        {
            Level++;
            Experience = 0;
            LevelGained?.Invoke(Level);
        }

        NotifyExperienceChanged();
    }

    internal void Restore(int level, int experience, int money)
    {
        Level = Mathf.Max(0, level);
        Experience = Mathf.Max(0, experience);
        SetMoney(money);
        NotifyExperienceChanged();
    }

    private void NotifyExperienceChanged() => ExperienceChanged?.Invoke(Experience, RequiredExperience);
}
