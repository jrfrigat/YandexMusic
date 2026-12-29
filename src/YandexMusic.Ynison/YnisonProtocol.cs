namespace YandexMusic.Ynison;

/// <summary>The Ynison wire protocol version a client negotiates with the server.</summary>
public enum YnisonProtocol
{
    /// <summary>The original protocol, with whole-state updates and commands embedded in them.</summary>
    V1 = 1,

    /// <summary>The second protocol, where a remote sends commands and the active device reports state.</summary>
    V2 = 2,

    /// <summary>
    /// Starts with <see cref="V2"/> and falls back to <see cref="V1"/> when the server asks for it.
    /// </summary>
    Auto = 3,
}
