using System;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    [SerializeField, Min(10)] private int startingMoney;

    [Header("엔딩")]
    [SerializeField, Min(1)] private int endingMoneyGoal = 1000000;
    private EndingController ending;

    [Header("스크래치 봇 해금 상태")]
    [SerializeField] private int scratchBotUnlockLevel = 6;
    public bool CanUnlockScratchBot { get; private set; }
    public bool IsScratchBotUnlocked { get; private set; }
    public event Action OnScratchBotUnlockAvailable;

    private ItemSpawner itemSpawner;
    internal ItemSpawner ItemSpawner => itemSpawner;
    internal RectTransform TableEffectParent => itemSpawner != null ? itemSpawner.TableEffectParent : null;
    private bool hasRestoredPlayerState;

    internal PlayerProgress Progress { get; } = new PlayerProgress();

    public int Level => Progress.Level;
    public int Exp => Progress.Experience;
    public int Money => Progress.Money;

    public event Action<int> OnLevelChanged;
    internal UnlockEffect.Scheduler UnlockEffects { get; private set; }
    public PlayerUpgradeManager Upgrades { get; private set; }
    private float coinSizeUpgradeMultiplier = 1f;

    [Header("Lottery Base Feel (Upgrade Multiplier Applied On Top)")]
    [SerializeField][Range(0.1f, 1f)] private float lotteryBaseSizeScale = 0.45f;
    [SerializeField][Range(0.05f, 1f)] private float lotteryBaseAlphaScale = 0.25f;
    [SerializeField] [Range(0.1f, 1f)] private float cleanThreshold = 0.7f; 
    public float LotteryBaseSizeScale => lotteryBaseSizeScale;
    public float LotteryBaseAlphaScale => lotteryBaseAlphaScale;
    public float CoinSizeMultiplier => coinSizeUpgradeMultiplier *
        ((Upgrades?.GetLevel(UpgradeType.Kind) ?? 0) <= 1 ? 0.5f : 1f);
    public float CoinAlphaMultiplier { get; private set; } = 1f;
    public float LuckMultiplier { get; private set; } = 1f;
    public float CleanThreshold => cleanThreshold;


    private void Awake()
    {
        Upgrades = new PlayerUpgradeManager(this);
        UnlockEffects = new UnlockEffect.Scheduler(this);
        ending = new EndingController(endingMoneyGoal);
        Progress.LevelGained += HandleLevelGained;
        if (itemSpawner == null)
            itemSpawner = FindFirstObjectByType<ItemSpawner>();

        FindFirstObjectByType<UpgradeUnlock>(FindObjectsInactive.Include)?.Initialize(this);
    }

    private void Start()
    {
        if (hasRestoredPlayerState)
            return;

        Progress.Restore(0, 0, startingMoney);
    }

    public void SetMoney(int amount) => Progress.SetMoney(amount);
    public void AddMoney(int amount) => Progress.AddMoney(amount);
    public bool TrySpendMoney(int amount) => Progress.TrySpendMoney(amount);
    public void AddExp(int amount) => Progress.AddExperience(amount);

    private void HandleLevelGained(int level)
    {
        GameAudio.Play(SoundEffect.LevelUp);
        PhoneEventController.Instance?.CheckLevelEvents(level);
        CheckScratchBotUnlock(level);
        OnLevelChanged?.Invoke(level);
    }

    public void ApplySaveData(
        int savedLevel,
        int savedExp,
        int savedMoney,
        bool canUnlockBot,
        bool isBotUnlockedByLevel)
    {
        hasRestoredPlayerState = true;
        bool meetsBotUnlockLevel = Mathf.Max(0, savedLevel) >= scratchBotUnlockLevel;
        CanUnlockScratchBot = canUnlockBot || meetsBotUnlockLevel;
        IsScratchBotUnlocked = isBotUnlockedByLevel || meetsBotUnlockLevel;
        Progress.Restore(savedLevel, savedExp, savedMoney);

        if (CanUnlockScratchBot)
            OnScratchBotUnlockAvailable?.Invoke();

        UnlockEffects.SuppressAutomaticOnRestore();
        OnLevelChanged?.Invoke(Level);
    }

    private void LateUpdate()
    {
        // Let payout and saved-state restoration finish before locking gameplay.
        if (!ending.TryBegin(Money))
            UnlockEffects.Tick();
    }

    private void OnDestroy()
    {
        Progress.LevelGained -= HandleLevelGained;
        ending?.RestoreTimeScale();
    }

    private void CheckScratchBotUnlock(int currentLevel)
    {
        if (CanUnlockScratchBot || currentLevel < scratchBotUnlockLevel)
            return;

        CanUnlockScratchBot = true;
        IsScratchBotUnlocked = true;
        OnScratchBotUnlockAvailable?.Invoke();
    }

#if UNITY_EDITOR
    private void Update()
    {
        if (!ending.IsLocked)
            PlayerProgressDebugInput.Update(Progress);
    }
#endif

    public void UpgradeCursorSize(int level)
    {
        coinSizeUpgradeMultiplier = 1f + 0.2f * level;
    }

    public void UpgradeLeadCoinAlpha(int level)
    {
        CoinAlphaMultiplier = 1f + 0.25f * level;
    }

    public void UpgradeLuck(int level)
    {
        LuckMultiplier = 1f + 0.1f * level;
    }
}