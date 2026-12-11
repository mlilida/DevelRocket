using UnityEngine;
using UnityEngine.EventSystems;

public class ScratchedLotteryClickHandler : MonoBehaviour, IPointerClickHandler
{
    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.dragging)
            return;

        IInspectableSource target = GetComponentInParent<IInspectableSource>();
        ScratchBot.TryRevealFromAnyBot(target is Component item ? item.gameObject : gameObject);
    }
}