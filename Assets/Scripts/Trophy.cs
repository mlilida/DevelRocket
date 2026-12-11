using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class Trophy : MonoBehaviour, IInspectableSource
{
    [Header("데이터 (ScriptableObject)")]
    [SerializeField] private TrophyData trophyData;

    [Header("UI 버튼")]
    [SerializeField] private Button TrophyButton;
    private GameObject stainOverlay;

    internal TableItemPool Pool { get; set; }

    public TrophyData Data => trophyData;
    private int sellPriceAtSpawn;
    private float breakChanceAtSpawn;
    public bool IsCleaned { get; private set; }
    public int Reward { get; private set; }



    private void OnEnable()
    {
        sellPriceAtSpawn = trophyData != null ? trophyData.GetSellPriceAfterClean() : 0;
        breakChanceAtSpawn = trophyData != null ? trophyData.GetBreakChance() : 0f;
    }

    internal void ResetForPool()
    {
        IsCleaned = false;
        Reward = 0;
        RemoveOverlay();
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

    public void HandleClick()
    {
        if (InspectViewManager.Instance != null && InspectViewManager.Instance.IsInspecting)
            return;

        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
        {

        }

        InspectViewManager.Instance?.OpenInspect(this);
        if(IsCleaned)
            InspectViewManager.Instance?.OnCleaned(this);
    }

    public Sprite GetInspectSprite()
    {
        if (trophyData == null) return null;
        return trophyData.inspectSprite != null ? trophyData.inspectSprite : trophyData.tableSprite;
    }
    public Sprite GetRustedSprite()
    {
        if (trophyData == null) return null;
        return trophyData.stainSprite != null ? trophyData.stainSprite : trophyData.tableSprite;
    }
    public Sprite GetBrokenSprite()
    {
        if (trophyData == null) return null;
        return trophyData.brokenSprite != null ? trophyData.brokenSprite : trophyData.tableSprite;
    }
    public float GetInspectScale()
    {
        return 1f;
    }

    public void OpenInDetailPanel(InspectDetailPanel detailPanel)
    {
        if (detailPanel == null || trophyData == null) return;
        detailPanel.ShowDish(trophyData, sellPriceAtSpawn, breakChanceAtSpawn);
    }
    public GameObject GetStainOverlay()
    {
        return stainOverlay;
    }

    public void SetStainOverlay(GameObject overlay)
    {
        stainOverlay = overlay;
        stainOverlay.GetComponent<Scratchable>().CurrentItem = this;
    }

    public void CompleteScratch()
    {
        if (trophyData == null || IsCleaned) return;
        IsCleaned = true;
        Reward = Random.value < breakChanceAtSpawn
            ? -Mathf.Abs(trophyData.breakPenalty)
            : sellPriceAtSpawn;
        // InspectViewManager.Instance?.PlayScratchComplete();
    }

    public void Consume()
    {
        if (!TableItemPool.TryReturn(gameObject))
            Destroy(gameObject);
    }
}