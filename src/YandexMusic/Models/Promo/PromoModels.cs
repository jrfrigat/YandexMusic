using YandexMusic.Models;
using YandexMusic.Models.Albums;
using YandexMusic.Models.Artists;

namespace YandexMusic.Models.Promo;

/// <summary>The state of a promotional album campaign.</summary>
public sealed class PromoAlbum
{
    /// <summary>Whether the campaign is active for the current user.</summary>
    public bool? Active { get; init; }
}

/// <summary>Analytics parameters appended to a promotional banner link.</summary>
public sealed class PromoUtm
{
    /// <summary>The UTM source.</summary>
    public string? UtmSource { get; init; }

    /// <summary>The UTM medium.</summary>
    public string? UtmMedium { get; init; }

    /// <summary>The UTM campaign.</summary>
    public string? UtmCampaign { get; init; }

    /// <summary>The UTM group.</summary>
    public string? UtmGroup { get; init; }

    /// <summary>The UTM content.</summary>
    public string? UtmContent { get; init; }

    /// <summary>The UTM term.</summary>
    public string? UtmTerm { get; init; }
}

/// <summary>The playback analytics parameters of a promotional banner.</summary>
public sealed class PromoPlaybackParams
{
    /// <summary>The Yandex Direct click identifier, when present.</summary>
    public string? Yclid { get; init; }

    /// <summary>The UTM tags, when present.</summary>
    public PromoUtm? Utm { get; init; }
}

/// <summary>An impression or click tracking URL of a promotional banner.</summary>
public sealed class PromoImpression
{
    /// <summary>The tracking URL to request.</summary>
    public string? Url { get; init; }

    /// <summary>The time offset of the tracking event, in milliseconds, when reported.</summary>
    public int? TimeMs { get; init; }
}

/// <summary>The click-tracking data of a single promotional banner.</summary>
public sealed class PromoBannerReporting
{
    /// <summary>The click tracking URL.</summary>
    public string? ClickUrl { get; init; }
}

/// <summary>The tracking URLs of the whole promotional banners block.</summary>
public sealed class PromoBannersReporting
{
    /// <summary>The block render tracking URL, when present.</summary>
    public PromoImpression? BlockRender { get; init; }

    /// <summary>The block impression tracking URL, when present.</summary>
    public PromoImpression? BlockImpression { get; init; }

    /// <summary>The advertisement impression tracking data, when present.</summary>
    public PromoImpression? AdImpressions { get; init; }
}

/// <summary>A promotional banner promoting an album.</summary>
public sealed class PromoBanner
{
    /// <summary>The promoted album, when present.</summary>
    public Album? Album { get; init; }

    /// <summary>The artists of the banner.</summary>
    public IReadOnlyList<Artist>? Artists { get; init; }

    /// <summary>The banner cover, when present.</summary>
    public Cover? Cover { get; init; }

    /// <summary>How the cover content is fitted into the banner.</summary>
    public string? CoverContentMode { get; init; }

    /// <summary>The identifier of the advertising artist, when present.</summary>
    public string? AdvertiserArtistId { get; init; }

    /// <summary>The playback analytics parameters, when present.</summary>
    public PromoPlaybackParams? PlaybackParams { get; init; }

    /// <summary>The per-banner tracking data, when present.</summary>
    public PromoBannerReporting? Reporting { get; init; }

    /// <summary>The ad impression tracking data, when present.</summary>
    public PromoImpression? AdImpressions { get; init; }
}

/// <summary>The promotional banners block: the banners and the block tracking data.</summary>
public sealed class PromoBanners
{
    /// <summary>The album banners in the block.</summary>
    public IReadOnlyList<PromoBanner>? AlbumBanners { get; init; }

    /// <summary>The block-level tracking data, when present.</summary>
    public PromoBannersReporting? Reporting { get; init; }
}

/// <summary>The call-to-action button of a promotional card.</summary>
public sealed class PromoCardButton
{
    /// <summary>The button label.</summary>
    public string? Title { get; init; }

    /// <summary>The cover image URL shown on the button.</summary>
    public string? CoverUrl { get; init; }

    /// <summary>The deep link the button opens.</summary>
    public string? Deeplink { get; init; }
}

/// <summary>The wave attached to a promotional card.</summary>
public sealed class PromoCardWave
{
    /// <summary>The wave title.</summary>
    public string? Title { get; init; }

    /// <summary>The station the wave plays as.</summary>
    public string? Station { get; init; }

    /// <summary>The wave image URL.</summary>
    public string? ImageUrl { get; init; }
}

/// <summary>A promotional card shown on the rewind screen.</summary>
public sealed class PromoCard
{
    /// <summary>The kind of cover the card uses.</summary>
    public string? CoverType { get; init; }

    /// <summary>The background image URL.</summary>
    public string? BackgroundImageUrl { get; init; }

    /// <summary>The background image description for accessibility.</summary>
    public string? BackgroundImageDescription { get; init; }

    /// <summary>The accent color of the card button, in HEX.</summary>
    public string? ButtonAccentColor { get; init; }

    /// <summary>The wave of the card, when present.</summary>
    public PromoCardWave? CustomWave { get; init; }

    /// <summary>The call-to-action button of the card, when present.</summary>
    public PromoCardButton? ActionButton { get; init; }
}

/// <summary>The promotional cards of a campaign.</summary>
public sealed class PromoCards
{
    /// <summary>The cards in the order the server returned them.</summary>
    public IReadOnlyList<PromoCard>? Cards { get; init; }
}
