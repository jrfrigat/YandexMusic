namespace YandexMusic.Exceptions;

/// <summary>
/// Raised when the Ynison server did not answer in time: no initial state arrived, or a command
/// that waits for the server's reply (for example transferring playback) timed out.
/// </summary>
public class YandexMusicYnisonTimeoutException : YandexMusicYnisonException
{
    /// <summary>Creates the exception with a message.</summary>
    /// <param name="message">The failure description.</param>
    public YandexMusicYnisonTimeoutException(string message)
        : base(message)
    {
    }

    /// <summary>Creates the exception with a message and a cause.</summary>
    /// <param name="message">The failure description.</param>
    /// <param name="innerException">The exception that caused the failure.</param>
    public YandexMusicYnisonTimeoutException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

/// <summary>Raised when a command needs a live connection that is not available or was lost.</summary>
public class YandexMusicYnisonConnectionClosedException : YandexMusicYnisonException
{
    /// <summary>Creates the exception with a message.</summary>
    /// <param name="message">The failure description.</param>
    public YandexMusicYnisonConnectionClosedException(string message)
        : base(message)
    {
    }

    /// <summary>Creates the exception with a message and a cause.</summary>
    /// <param name="message">The failure description.</param>
    /// <param name="innerException">The exception that caused the failure.</param>
    public YandexMusicYnisonConnectionClosedException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

/// <summary>
/// Raised when a command needs an active (sound-playing) device and the session has none.
/// </summary>
public class YandexMusicYnisonNoActiveDeviceException : YandexMusicYnisonException
{
    /// <summary>Creates the exception with a message.</summary>
    /// <param name="message">The failure description.</param>
    public YandexMusicYnisonNoActiveDeviceException(string message)
        : base(message)
    {
    }
}

/// <summary>
/// Raised when a queue index is outside the queue, an index is repeated where one edit requires unique
/// indices, or a track switch leaves the queue without repeat-all.
/// </summary>
public class YandexMusicYnisonQueueBoundaryException : YandexMusicYnisonException
{
    /// <summary>Creates the exception with a message.</summary>
    /// <param name="message">The failure description.</param>
    public YandexMusicYnisonQueueBoundaryException(string message)
        : base(message)
    {
    }
}

/// <summary>
/// Raised when a queue edit or a start was prepared against a queue that was replaced in the
/// meantime, or when a newer start superseded the one being built.
/// </summary>
public class YandexMusicYnisonConflictException : YandexMusicYnisonException
{
    /// <summary>Creates the exception with a message.</summary>
    /// <param name="message">The failure description.</param>
    public YandexMusicYnisonConflictException(string message)
        : base(message)
    {
    }
}

/// <summary>
/// Raised before sending when the connected protocol, the queue kind or the source does not
/// support the requested action (for example editing a generative queue).
/// </summary>
public class YandexMusicYnisonUnsupportedException : YandexMusicYnisonException
{
    /// <summary>Creates the exception with a message.</summary>
    /// <param name="message">The failure description.</param>
    public YandexMusicYnisonUnsupportedException(string message)
        : base(message)
    {
    }
}

/// <summary>Raised when the server does not accept the chosen Ynison protocol version.</summary>
public class YandexMusicYnisonProtocolException : YandexMusicYnisonException
{
    /// <summary>Creates the exception with a message.</summary>
    /// <param name="message">The failure description.</param>
    public YandexMusicYnisonProtocolException(string message)
        : base(message)
    {
    }

    /// <summary>Creates the exception with a message and a cause.</summary>
    /// <param name="message">The failure description.</param>
    /// <param name="innerException">The exception that caused the failure.</param>
    public YandexMusicYnisonProtocolException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
