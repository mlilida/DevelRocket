using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static UnityEngine.Object;

internal sealed class EndingController
{
    private readonly int moneyGoal;
    private float timeScaleBeforeEnding;

    internal bool IsLocked { get; private set; }

    internal EndingController(int moneyGoal)
    {
        this.moneyGoal = moneyGoal;
    }

    internal bool TryBegin(int money)
    {
        if (IsLocked)
            return true;

        if (moneyGoal <= 0 || money < moneyGoal || PhoneEventController.Instance == null ||
            !PhoneEventController.Instance.TryRingEndingCall(out PhoneCallTrigger phone))
            return false;

        LockForEndingCall(phone);
        return true;
    }

    private void LockForEndingCall(PhoneCallTrigger phone)
    {
        IsLocked = true;
        FindFirstObjectByType<PausePanelController>()?.ContinueGame();
        FindFirstObjectByType<InspectViewManager>()?.CloseInspect();
        var dialogue = DialogueManager.Instance;
        dialogue?.DismissForEndingCall();

        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);

        foreach (Graphic graphic in FindObjectsByType<Graphic>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!graphic.transform.IsChildOf(phone.transform) &&
                (dialogue == null || !dialogue.OwnsDialogueGraphic(graphic)))
                graphic.raycastTarget = false;
        }

        foreach (Selectable control in FindObjectsByType<Selectable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (control.gameObject != phone.gameObject)
                control.interactable = false;
        }

        DisableGameplayUpdates<PhysicsRaycaster>();
        DisableGameplayUpdates<PausePanelController>();
        DisableGameplayUpdates<Scratchable>();
        DisableGameplayUpdates<ScratchBot>();
        DisableGameplayUpdates<ItemSpawner>();

        phone.SetPaused(false);
        timeScaleBeforeEnding = Time.timeScale;
        Time.timeScale = 0f;
    }

    private static void DisableGameplayUpdates<T>() where T : Behaviour
    {
        foreach (T behaviour in FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            behaviour.enabled = false;
    }

    internal void RestoreTimeScale()
    {
        if (IsLocked)
            Time.timeScale = timeScaleBeforeEnding;
    }
}
