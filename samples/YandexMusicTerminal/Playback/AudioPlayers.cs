namespace YandexMusicTerminal.Playback;

/// <summary>Builds the real audio backend on Windows, or the simulated one everywhere else.</summary>
public static class AudioPlayers
{
    /// <summary>Creates a fresh audio player for one consumer.</summary>
    /// <returns>The audio backend to drive.</returns>
    public static IAudioPlayer Create()
    {
        IAudioPlayer? real = null;
#if WINDOWS
        if (OperatingSystem.IsWindows())
        {
            real = new NAudioPlayer();
        }
#endif
        return new ResilientAudioPlayer(real, new SimulatedAudioPlayer());
    }
}
