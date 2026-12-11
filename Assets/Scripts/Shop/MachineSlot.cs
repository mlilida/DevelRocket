using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MachineSlot : MonoBehaviour
{
    [Header("장비 정보")]
    [SerializeField] private string equipmentName;
    [SerializeField, Min(0)] private int equipmentPrice;
    [SerializeField] private GameObject equipmentPrefab;

    [Header("UI")]
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text priceText;
    [SerializeField] private Button purchaseButton;
    [SerializeField] private TMP_Text purchaseText;
    [SerializeField] private Image equipmentImage;

    [Header("잠금 조건")]
    [SerializeField] private GameObject lockOverlay;
    [SerializeField] private bool isScratchBotSlot;
    [SerializeField] private bool requiresScratchBotUnlocked;

    private MachineShop shop;
    private ScratchBotUpgradeSlot upgradeSlot;
    private GameObject equippedPrefab;
    private int unlockLevel;

    internal int Price => equipmentPrice;
    internal GameObject EquipmentPrefab => equippedPrefab;
    internal bool IsLocked { get; private set; }
    internal bool IsScratchBotSlot => isScratchBotSlot;
    internal bool IsUpgradeSlot => upgradeSlot != null;
    internal Button PurchaseButton => purchaseButton;

    internal string EquipmentKey => !string.IsNullOrWhiteSpace(equipmentName)
        ? equipmentName
        : equipmentPrefab != null ? equipmentPrefab.name : gameObject.name;

    internal void Initialize(MachineShop owner, int requiredLevel, GameObject prefabOverride)
    {
        shop = owner;
        unlockLevel = requiredLevel;
        equippedPrefab = prefabOverride != null ? prefabOverride : equipmentPrefab;
        upgradeSlot = GetComponent<ScratchBotUpgradeSlot>();

        if (isScratchBotSlot)
        {
            Localization.Bind(nameText, $"machine.{(equipmentName ?? string.Empty).ToLowerInvariant()}", equipmentName);
            Localization.BindAuthoredLabels(gameObject);
        }
        else if (nameText != null)
        {
            nameText.text = equipmentName;
        }

        if (priceText != null)
            priceText.text = equipmentPrice.ToString();
        if (purchaseText != null)
            purchaseText.text = string.Empty;
        if (purchaseButton != null && !IsUpgradeSlot)
            purchaseButton.onClick.AddListener(Purchase);
    }

    internal void RefreshState(int playerLevel, bool botUnlocked, bool purchased)
    {
        IsLocked = !purchased && (playerLevel < unlockLevel || (requiresScratchBotUnlocked && !botUnlocked));
        if (lockOverlay != null)
            lockOverlay.SetActive(IsLocked);

        if (IsUpgradeSlot)
        {
            upgradeSlot.RefreshLock();
            return;
        }

        if (purchaseButton != null)
            purchaseButton.interactable = !IsLocked && !purchased;
        if (purchased)
        {
            if (equipmentImage != null)
                equipmentImage.color = Color.gray;
            Localization.Bind(purchaseText, "shop.sold_out", "Sold Out");
        }
    }

    private void OnDestroy()
    {
        if (purchaseButton != null && !IsUpgradeSlot)
            purchaseButton.onClick.RemoveListener(Purchase);
    }

    public void Purchase()
    {
        if (shop != null)
            shop.TryPurchase(this);
    }
}
