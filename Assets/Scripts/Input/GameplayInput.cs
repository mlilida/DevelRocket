using UnityEngine;
using UnityEngine.InputSystem;

internal static class GameplayInput
{
    internal static Vector2 PointerPosition => pointerPosition.ReadValue<Vector2>();
    private static InputAction pointerPosition;
    internal static InputAction PrimaryClick { get; private set; }
    internal static InputAction AdvanceDialogue { get; private set; }
    internal static InputAction TogglePause { get; private set; }
    internal static InputAction DebugSpawnItem { get; private set; }
    internal static InputAction DebugLevelUp { get; private set; }
    internal static InputAction DebugAddGold { get; private set; }
    internal static InputAction DebugReachEnding { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void BindActions()
    {
        InputActionMap gameplay = InputSystem.actions.FindActionMap("Gameplay", throwIfNotFound: true);
        pointerPosition = gameplay.FindAction("PointerPosition", throwIfNotFound: true);
        PrimaryClick = gameplay.FindAction(nameof(PrimaryClick), throwIfNotFound: true);
        AdvanceDialogue = gameplay.FindAction(nameof(AdvanceDialogue), throwIfNotFound: true);
        TogglePause = gameplay.FindAction(nameof(TogglePause), throwIfNotFound: true);
        DebugSpawnItem = gameplay.FindAction(nameof(DebugSpawnItem), throwIfNotFound: true);
        DebugLevelUp = gameplay.FindAction(nameof(DebugLevelUp), throwIfNotFound: true);
        DebugAddGold = gameplay.FindAction(nameof(DebugAddGold), throwIfNotFound: true);
        DebugReachEnding = gameplay.FindAction(nameof(DebugReachEnding), throwIfNotFound: true);
        gameplay.Enable();
    }
}
