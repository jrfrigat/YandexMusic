namespace YandexMusic.Ynison;

/// <summary>Connection lifecycle hooks for derived clients such as the player.</summary>
public partial class YnisonClient
{
    /// <summary>
    /// Called right after the registration request of a fresh state connection was sent, before
    /// incoming frames are processed. The default does nothing; a player overrides it to apply
    /// per-connection session parameters.
    /// </summary>
    /// <param name="cancellationToken">A token that stops the connection.</param>
    /// <returns>A task that completes when the hook has finished.</returns>
    protected virtual Task OnStateSocketConnectedAsync(CancellationToken cancellationToken)
        => Task.CompletedTask;

    /// <summary>
    /// Called once after <see cref="RunAsync"/> stops for any reason (cancellation, disposal, a
    /// closed socket or a terminal server error), after the connection state became disconnected.
    /// The default does nothing; a player overrides it to stop local playback.
    /// </summary>
    protected virtual void OnConnectionEnded()
    {
    }
}
