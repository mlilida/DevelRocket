using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static UnityEngine.Object;

internal static class UpgradeSnapshotStore
{
    [Serializable]
    private class ProductProgressSnapshot
    {
        public string productId;
        public int level;
        public int experience;
    }

    [Serializable]
    private class PauseUpgradeSaveSnapshot
    {
        public bool isUpgradeUnlocked;
        public List<UpgradeSaveEntry> slots = new List<UpgradeSaveEntry>();
        public List<ProductProgressSnapshot> productProgresses = new List<ProductProgressSnapshot>();
    }

    private const string UpgradeUnlockedPrefKey = "UpgradePanel_IsUnlocked";
    private static string UpgradeSnapshotPath =>
        Path.Combine(Application.persistentDataPath, "upgrade_panel_save.json");

    internal static void Save(UpgradeUnlock upgradeUnlock)
    {
        if (upgradeUnlock == null)
            upgradeUnlock = FindFirstObjectByType<UpgradeUnlock>(FindObjectsInactive.Include);

        bool unlocked = (upgradeUnlock != null && upgradeUnlock.IsUnlocked) ||
                        PlayerPrefs.GetInt(UpgradeUnlockedPrefKey, 0) == 1;

        PlayerPrefs.SetInt(UpgradeUnlockedPrefKey, unlocked ? 1 : 0);
        PlayerPrefs.Save();

        PauseUpgradeSaveSnapshot snapshot = new PauseUpgradeSaveSnapshot
        {
            isUpgradeUnlocked = unlocked
        };

        UpgradeSlot[] slots = FindObjectsByType<UpgradeSlot>(FindObjectsSortMode.None);
        foreach (UpgradeSlot slot in slots)
        {
            if (slot == null) continue;
            snapshot.slots.Add(new UpgradeSaveEntry
            {
                upgradeType = slot.UpgradeTypeValue,
                level = slot.UpgradeLevelValue,
                cost = slot.UpgradeCostValue
            });
        }

        CollectProductProgresses(snapshot.productProgresses);

        File.WriteAllText(UpgradeSnapshotPath, JsonUtility.ToJson(snapshot, true));
    }

    private static void CollectProductProgresses(List<ProductProgressSnapshot> targetList)
    {
        if (targetList == null)
            return;

        targetList.Clear();

        ProductProgress progress = FindFirstObjectByType<ProductProgress>();
        if (progress == null)
            return;

        foreach (ProductProgress.SaveEntry entry in progress.GetSaveEntries())
        {
            targetList.Add(new ProductProgressSnapshot
            {
                productId = entry.productId,
                level = entry.level,
                experience = entry.experience
            });
        }
    }

    private static void ApplyProductProgresses(List<ProductProgressSnapshot> savedList)
    {
        if (savedList == null || savedList.Count == 0)
            return;

        ProductProgress progress = FindFirstObjectByType<ProductProgress>();
        if (progress == null)
            return;

        List<ProductProgress.SaveEntry> restoreList = new List<ProductProgress.SaveEntry>(savedList.Count);
        foreach (ProductProgressSnapshot item in savedList)
        {
            if (item == null || string.IsNullOrWhiteSpace(item.productId))
                continue;

            restoreList.Add(new ProductProgress.SaveEntry
            {
                productId = item.productId,
                level = item.level,
                experience = item.experience
            });
        }

        progress.RestoreSaveEntries(restoreList);
    }

    internal static void Load(UpgradeUnlock upgradeUnlock)
    {
        if (upgradeUnlock == null)
            upgradeUnlock = FindFirstObjectByType<UpgradeUnlock>(FindObjectsInactive.Include);

        bool prefUnlocked = PlayerPrefs.GetInt(UpgradeUnlockedPrefKey, 0) == 1;
        if (!File.Exists(UpgradeSnapshotPath))
        {
            if (prefUnlocked && upgradeUnlock != null)
                upgradeUnlock.ApplySavedUnlockState(true);
            return;
        }

        PauseUpgradeSaveSnapshot snapshot = JsonUtility.FromJson<PauseUpgradeSaveSnapshot>(
            File.ReadAllText(UpgradeSnapshotPath));
        if (snapshot == null)
            return;

        bool unlocked = snapshot.isUpgradeUnlocked || prefUnlocked;
        if (unlocked)
        {
            PlayerPrefs.SetInt(UpgradeUnlockedPrefKey, 1);
            PlayerPrefs.Save();
        }

        if (upgradeUnlock != null)
            upgradeUnlock.ApplySavedUnlockState(unlocked);

        if (snapshot.slots != null && snapshot.slots.Count > 0)
        {
            UpgradeSlot[] slots = FindObjectsByType<UpgradeSlot>(FindObjectsSortMode.None);
            foreach (UpgradeSlot slot in slots)
            {
                if (slot == null) continue;
                foreach (UpgradeSaveEntry savedSlot in snapshot.slots)
                {
                    if (savedSlot != null && savedSlot.upgradeType == slot.UpgradeTypeValue)
                    {
                        slot.ApplySaveData(savedSlot.level, savedSlot.cost);
                        break;
                    }
                }
            }
        }

        ApplyProductProgresses(snapshot.productProgresses);
    }

    internal static void Delete()
    {
        PlayerPrefs.SetInt(UpgradeUnlockedPrefKey, 0);
        PlayerPrefs.Save();

        if (File.Exists(UpgradeSnapshotPath))
            File.Delete(UpgradeSnapshotPath);
    }
}
