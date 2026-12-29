namespace YandexMusic.Models.Account;

/// <summary>The subscriptions the account holds and those available to it.</summary>
public sealed class Masterhub
{
    /// <summary>The subscriptions currently active on the account, when reported.</summary>
    public IReadOnlyList<MasterhubSubscription>? ActiveSubscriptions { get; init; }

    /// <summary>The subscriptions available to the account, when reported.</summary>
    public IReadOnlyList<MasterhubSubscription>? AvailableSubscriptions { get; init; }
}

/// <summary>One subscription entry inside <see cref="Masterhub"/>.</summary>
/// <remarks>The API fields of the entry are not known yet; unknown fields are ignored during deserialization.</remarks>
public sealed class MasterhubSubscription
{
}
