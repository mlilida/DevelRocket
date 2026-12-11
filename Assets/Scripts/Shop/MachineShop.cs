using System.Collections.Generic;
using UnityEngine;

public class MachineShop : MonoBehaviour
{
    [System.Serializable]
    private class EquipmentEntry
    {
        public GameObject slotPrefab;
        [Min(0)] public int unlockLevel;
        public GameObject equipmentPrefabOverride;
    }

    [SerializeField] private List<EquipmentEntry> equipmentList = new List<EquipmentEntry>();
    [SerializeField] private Transform equipmentContent;
    [SerializeField] private GameManager gameManager;

    private readonly List<MachineSlot> slots = new List<MachineSlot>();
    private readonly HashSet<string> purchasedEquipmentNames = new HashSet<string>();
    private readonly Dictionary<string, GameObject> placedEquipment = new Dictionary<string, GameObject>();
    private ItemSpawner itemSpawner;
    private ScratchBotUpgradeManager botUpgrades;

    public IReadOnlyCollection<string> PurchasedEquipmentNames => purchasedEquipmentNames;

    private void Start()
    {
        if (gameManager == null)
            gameManager = FindFirstObjectByType<GameManager>();

        itemSpawner = FindFirstObjectByType<ItemSpawner>();
        botUpgrades = ScratchBotUpgradeManager.Instance;

        if (equipmentContent != null)
        {
            foreach (EquipmentEntry entry in equipmentList)
            {
                if (entry?.slotPrefab == null || !entry.slotPrefab.TryGetComponent<MachineSlot>(out var prefabSlot))
                    continue;

                MachineSlot slot = Instantiate(prefabSlot, equipmentContent);
                slot.Initialize(this, entry.unlockLevel, entry.equipmentPrefabOverride);
                slots.Add(slot);
            }
        }

        if (gameManager != null)
            gameManager.OnLevelChanged += RefreshSlots;
        if (botUpgrades != null)
            botUpgrades.OnUpgraded += RefreshSlots;

        RestorePlacement();
    }

    private void OnDestroy()
    {
        if (gameManager != null)
            gameManager.OnLevelChanged -= RefreshSlots;
        if (botUpgrades != null)
            botUpgrades.OnUpgraded -= RefreshSlots;
    }

    internal bool TryPurchase(MachineSlot slot)
    {
        if (gameManager == null || itemSpawner == null || slot.IsLocked || slot.IsUpgradeSlot)
            return false;

        string key = slot.EquipmentKey;
        if (IsPurchased(slot) || !gameManager.TrySpendMoney(slot.Price))
            return false;

        if (!TryPlace(slot))
        {
            gameManager.AddMoney(slot.Price);
            return false;
        }

        purchasedEquipmentNames.Add(key);
        if (slot.IsScratchBotSlot)
            botUpgrades.NotifyUpgraded();
        else
            RefreshSlots();

        GameAudio.Play(SoundEffect.Cash);
        return true;
    }

    public void RestorePurchasedEquipments(List<string> savedEquipmentNames)
    {
        purchasedEquipmentNames.Clear();
        if (savedEquipmentNames != null)
        {
            foreach (string name in savedEquipmentNames)
            {
                if (!string.IsNullOrWhiteSpace(name))
                    purchasedEquipmentNames.Add(name);
            }
        }

        RestorePlacement();
    }

    private void RestorePlacement()
    {
        bool botPlaced = false;
        foreach (MachineSlot slot in slots)
        {
            if (slot == null || slot.IsUpgradeSlot || !IsPurchased(slot))
                continue;

            if (TryPlace(slot) && slot.IsScratchBotSlot)
                botPlaced = true;
        }

        if (botPlaced)
            botUpgrades.NotifyUpgraded();
        else
            RefreshSlots();
    }

    private bool TryPlace(MachineSlot slot)
    {
        if (slot.IsScratchBotSlot)
            return botUpgrades != null && botUpgrades.TryUnlockAndPlaceBot();

        if (placedEquipment.TryGetValue(slot.EquipmentKey, out GameObject existing) && existing != null)
            return true;

        if (itemSpawner == null || !itemSpawner.TryPlaceEquipment(slot.EquipmentPrefab, out GameObject instance))
            return false;

        placedEquipment[slot.EquipmentKey] = instance;
        return true;
    }

    private bool IsPurchased(MachineSlot slot) =>
        purchasedEquipmentNames.Contains(slot.EquipmentKey) ||
        (slot.IsScratchBotSlot && botUpgrades != null && botUpgrades.isBotUnlocked);

    private void RefreshSlots() => RefreshSlots(gameManager != null ? gameManager.Level : 0);

    private void RefreshSlots(int playerLevel)
    {
        bool botUnlocked = botUpgrades != null && botUpgrades.isBotUnlocked;
        foreach (MachineSlot slot in slots)
        {
            if (slot != null)
                slot.RefreshState(playerLevel, botUnlocked, IsPurchased(slot));
        }
    }
}
