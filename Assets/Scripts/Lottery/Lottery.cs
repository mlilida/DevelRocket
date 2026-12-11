using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class Lottery : MonoBehaviour, IInspectableSource
{
    [Header("데이터 (ScriptableObject)")]
    [SerializeField] private LotteryData lotteryData;

    [Header("UI 버튼")]
    [SerializeField] private Image image;

    private GameObject stainOverlay;
    private Scratchable[] ownedScratchables;

    internal TableItemPool Pool { get; set; }

    public LotteryData Data => lotteryData;

    public int Reward { get; private set; }
    public bool IsJackpot { get; private set; }
    public int JackpotReward { get; set; }
    public bool IsCleaned { get; private set; } = false;
    public bool HasMatched { get; private set; }
    public List<LotteryIconData> currentLotteryIcons;
    private readonly List<int> currentOpened = new List<int>();
    private readonly HashSet<int> highlightedSlots = new HashSet<int>();
    private float rollLuckMultiplier = 1f;
    private GameManager gameManager;
    private UIJackpotEffectController jackpotEffectController;
    private readonly Dictionary<int, IconArea> slotAreasByIndex = new Dictionary<int, IconArea>();

    public void Awake()
    {
        var controller = GameObject.FindWithTag("GameController");
        gameManager = controller != null ? controller.GetComponent<GameManager>() : null;
        jackpotEffectController = controller != null ? controller.GetComponent<UIJackpotEffectController>() : null;
        Initialize(lotteryData);
    }

    private void OnEnable()
    {
        if (currentLotteryIcons == null)
            Initialize(lotteryData);
    }

    internal void ResetForPool()
    {
        RemoveOverlay();
        ownedScratchables = null;
        slotAreasByIndex.Clear();
        ResetResult();
        currentLotteryIcons = null;
    }

    private void ResetResult()
    {
        currentOpened.Clear();
        highlightedSlots.Clear();
        Reward = 0;
        IsJackpot = false;
        IsCleaned = false;
        HasMatched = false;
        JackpotReward = 0;
    }

    public void Initialize(LotteryData data)
    {
        lotteryData = data;
        ResetResult();

        if (lotteryData == null) return;

        if (image != null && lotteryData.tableSprite != null)
        {
            image.sprite = lotteryData.tableSprite;
        }

        gameManager ??= FindFirstObjectByType<GameManager>();
        rollLuckMultiplier = gameManager != null ? gameManager.LuckMultiplier : 1f;
        currentLotteryIcons = LotteryRules.RollWeightedIcons(lotteryData, rollLuckMultiplier);
        JackpotReward = LotteryRules.FindJackpotReward(lotteryData.availableIcons);
    }

    internal void ApplyLuckBeforeInspect()
    {
        if (lotteryData == null || IsCleaned || currentOpened.Count > 0 || gameManager == null)
            return;

        float currentLuck = gameManager.LuckMultiplier;
        if (Mathf.Approximately(currentLuck, rollLuckMultiplier))
            return;

        if (ownedScratchables != null && Array.Exists(ownedScratchables,
                scratchable => scratchable != null && (scratchable.HasScratchMarks || scratchable.IsCompleted)))
            return;

        rollLuckMultiplier = currentLuck;
        currentLotteryIcons = LotteryRules.RollWeightedIcons(lotteryData, rollLuckMultiplier);
    }

    public void HandleClick()
    {
        if (InspectViewManager.Instance != null && InspectViewManager.Instance.IsInspecting)
            return;

        InspectViewManager.Instance?.OpenInspect(this);
    }

    public Sprite GetInspectSprite()
    {
        if (lotteryData == null) return null;
        return lotteryData.inspectSprite != null ? lotteryData.inspectSprite : lotteryData.tableSprite;
    }

    public float GetInspectScale()
    {
        return 1f;
    }

    public void OpenInDetailPanel(InspectDetailPanel detailPanel)
    {
        if (detailPanel == null || lotteryData == null) return;
        detailPanel.ShowLottery(lotteryData, rollLuckMultiplier);
    }

    public void Consume()
    {
        if (!TableItemPool.TryReturn(gameObject))
            Destroy(gameObject);
    }

    public GameObject GetStainOverlay()
    {
        return stainOverlay;
    }

    public void SetStainOverlay(GameObject overlay, Scratchable[] scratchables)
    {
        stainOverlay = overlay;
        ownedScratchables = scratchables;
        slotAreasByIndex.Clear();

        if (scratchables == null) return;

        foreach (var scratchable in scratchables)
        {
            if (scratchable == null) continue;
            scratchable.CurrentItem = this;

            IconArea area = scratchable.OwnerIconArea != null
                ? scratchable.OwnerIconArea
                : scratchable.GetComponentInParent<IconArea>();

            if (area != null)
            {
                scratchable.OwnerIconArea = area;
                scratchable.SlotIndex = area.SlotIndex;
                slotAreasByIndex[scratchable.SlotIndex] = area;
            }
        }
    }

    private void OnDestroy() => RemoveOverlay();

    private void RemoveOverlay()
    {
        if (stainOverlay != null)
        {
            stainOverlay.SetActive(false);
            Destroy(stainOverlay);
            stainOverlay = null;
        }
    }

    public void CompleteScratch()
    {
        if (IsCleaned)
            return;

        IsCleaned = true;
    }

    public void RefreshScratchablesActiveState()
    {
        if (ownedScratchables == null) return;

        for (int i = 0; i < ownedScratchables.Length; i++)
        {
            if (ownedScratchables[i] == null) continue;
            bool isOpened = currentOpened.Contains(i);
            ownedScratchables[i].gameObject.SetActive(!isOpened);
        }
    }

    public void OpenAllSlotsByBot()
    {
        if (lotteryData == null) return;

        for (int i = 0; i < lotteryData.scratchCount; i++)
        {
            if (!currentOpened.Contains(i))
            {
                currentOpened.Add(i);
            }
        }

        RefreshScratchablesActiveState();
        EvaluateOpenedSlots(allowJackpotEffect: false);
    }

    public void TriggerJackpotIfNeeded()
    {
        if (!IsJackpot) return;

        if (jackpotEffectController == null)
        {
            GameObject controllerObj = GameObject.FindWithTag("GameController");
            if (controllerObj != null)
                jackpotEffectController = controllerObj.GetComponent<UIJackpotEffectController>();
        }

        if (jackpotEffectController == null)
        {
            Debug.LogWarning("jackpotEffectController가 할당되지 않았습니다.", this);
            return;
        }

        jackpotEffectController.TryPlayJackpot(Reward, JackpotReward);
    }

    public void HandleSlotCompleted(Scratchable slot)
    {
        if (slot == null || lotteryData == null) return;

        int slotIndex = slot.SlotIndex;
        if (currentOpened.Contains(slotIndex))
            return;

        currentOpened.Add(slotIndex);
        slot.gameObject.SetActive(false);

        if (currentOpened.Count >= lotteryData.scratchCount)
            CompleteScratch();

        EvaluateOpenedSlots(allowJackpotEffect: true);
    }

    private void EvaluateOpenedSlots(bool allowJackpotEffect)
    {
        if (lotteryData == null || currentLotteryIcons == null)
            return;

        var (reward, matchedLowestProbability, matchedSlots) = LotteryRules.Evaluate(
            lotteryData, currentLotteryIcons, currentOpened, rollLuckMultiplier);
        Reward = reward;
        matchedSlots.RemoveAll(slot => !highlightedSlots.Add(slot));

        if (matchedSlots.Count > 0)
        {
            HasMatched = true;
            PlayMatchGlowForSlots(matchedSlots);
        }

        if (matchedSlots.Count > 0 || IsCleaned)
            InspectViewManager.Instance?.RefreshLotteryResult(this);

        IsJackpot = Reward > 0 && (matchedLowestProbability || Reward == JackpotReward);
        if (allowJackpotEffect)
            TriggerJackpotIfNeeded();
    }

    private void PlayMatchGlowForSlots(List<int> slotIndices)
    {
        foreach (int slotIdx in slotIndices)
        {
            if (slotAreasByIndex.TryGetValue(slotIdx, out IconArea area) && area != null)
            {
                area.PlayMatchGlow();
            }
        }
    }
}