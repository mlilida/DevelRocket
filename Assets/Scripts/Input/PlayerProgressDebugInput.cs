#if UNITY_EDITOR
internal static class PlayerProgressDebugInput
{
    internal static void Update(PlayerProgress progress)
    {
        if (GameplayInput.DebugLevelUp.WasPressedThisFrame())
            progress.AddExperience(progress.RequiredExperience - progress.Experience);

        if (GameplayInput.DebugAddGold.WasPressedThisFrame())
            progress.AddMoney(1000);

        if (GameplayInput.DebugReachEnding.WasPressedThisFrame())
            progress.AddMoney(100000);
    }
}
#endif
