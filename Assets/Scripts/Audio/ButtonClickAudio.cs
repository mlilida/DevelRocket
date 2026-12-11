using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

internal static class ButtonClickAudio
{
    internal static void RegisterSceneButtons(Scene scene, LoadSceneMode mode)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
            RegisterButtons(root);
    }

    internal static void RegisterButtons(GameObject root)
    {
        foreach (Button button in root.GetComponentsInChildren<Button>(true))
            RegisterButton(button);
    }

    internal static void RegisterButton(Button button)
    {
        button.onClick.RemoveListener(PlayClick);
        if (button.GetComponentInParent<Draggable>(true) != null)
            return;

        var catalogSlot = button.GetComponentInParent<CatalogSlot>(true);
        if (catalogSlot != null && catalogSlot.PurchaseButton == button)
            return;

        button.onClick.AddListener(PlayClick);
    }

    private static void PlayClick()
    {
        GameAudio.Play(SoundEffect.Click);
    }
}
