using UnityEngine;

internal sealed class InspectAudio
{
    private const float ScratchSoundDuration = 0.08f;

    private readonly AudioSource scratchSound;
    private readonly AudioSource completionSound;
    private float scratchSoundUntil;

    internal InspectAudio(AudioSource scratchSound, AudioSource completionSound)
    {
        this.scratchSound = scratchSound;
        this.completionSound = completionSound;
    }

    internal void ReportScratch()
    {
        if (scratchSound == null || scratchSound.clip == null || Time.timeScale <= 0f)
            return;

        scratchSoundUntil = Time.unscaledTime + ScratchSoundDuration;
        if (!scratchSound.isPlaying)
            scratchSound.Play();
    }

    internal void PlayComplete()
    {
        if (completionSound != null && completionSound.clip != null)
            completionSound.PlayOneShot(completionSound.clip);
    }

    internal void Update(bool hasActiveTarget)
    {
        if (scratchSound != null && scratchSound.isPlaying &&
            (Time.timeScale <= 0f || !hasActiveTarget ||
             Time.unscaledTime >= scratchSoundUntil || GameplayInput.PrimaryClick.WasReleasedThisFrame()))
            scratchSound.Stop();
    }

    internal void Stop()
    {
        if (scratchSound != null)
            scratchSound.Stop();
    }
}
