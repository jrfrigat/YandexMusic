namespace YandexMusic.Models.DynamicPages;

/// <summary>The action of the main page communication.</summary>
public sealed class MainPageAction
{
    /// <summary>The in-app deep link the action opens.</summary>
    public string? Deeplink { get; init; }

    /// <summary>The web link the action opens.</summary>
    public string? Weblink { get; init; }
}

/// <summary>The animation of the main page communication cover.</summary>
public sealed class MainPageAnimation
{
    /// <summary>The animation URL.</summary>
    public string? Url { get; init; }

    /// <summary>How the animation repeats.</summary>
    public string? RepeatMode { get; init; }

    /// <summary>When the animation is launched.</summary>
    public string? LaunchPolicy { get; init; }
}

/// <summary>A static image of the main page communication cover.</summary>
public sealed class MainPageImage
{
    /// <summary>The image URL.</summary>
    public string? Url { get; init; }
}

/// <summary>The cover of the main page communication: a static image, an animation or both.</summary>
public sealed class MainPageCover
{
    /// <summary>The static image, when present.</summary>
    public MainPageImage? Image { get; init; }

    /// <summary>The animated image, when present.</summary>
    public MainPageAnimation? Animation { get; init; }
}

/// <summary>A small text label shown on the main page communication.</summary>
public sealed class MainPageLabel
{
    /// <summary>The label text.</summary>
    public string? Text { get; init; }

    /// <summary>The label color, in HEX.</summary>
    public string? Color { get; init; }
}

/// <summary>The communication shown on the main page: a cover, a label and an action.</summary>
public sealed class MainPageCommunication
{
    /// <summary>The cover image or animation, when present.</summary>
    public MainPageCover? Cover { get; init; }

    /// <summary>The label shown with the communication, when present.</summary>
    public MainPageLabel? Label { get; init; }

    /// <summary>The action triggered by the communication, when present.</summary>
    public MainPageAction? Action { get; init; }
}

/// <summary>The state of a dynamic promotional code activation.</summary>
public sealed class PromoCodeActivation
{
    /// <summary>The variant tag of the promotion, when present.</summary>
    public string? VariantTag { get; init; }

    /// <summary>The activation status reported by the server.</summary>
    public string? Status { get; init; }

    /// <summary>The machine-readable error code, when the activation failed.</summary>
    public string? ErrorCode { get; init; }

    /// <summary>The human-readable error description, when the activation failed.</summary>
    public string? ErrorDescription { get; init; }

    /// <summary>Whether the failed activation may be retried.</summary>
    public bool? ErrorIsRetryable { get; init; }
}

/// <summary>The DivKit payload shown by a splash screen.</summary>
public sealed class SplashScreenData
{
    /// <summary>The DivKit layout to render, when present.</summary>
    public DivLayout? Div { get; init; }
}

/// <summary>The rule deciding when a splash screen is shown.</summary>
public sealed class SplashScreenRule
{
    /// <summary>The rule kind.</summary>
    public string? Type { get; init; }

    /// <summary>The timeout of the rule, in milliseconds, when present.</summary>
    public int? TimeoutMs { get; init; }
}

/// <summary>An application splash screen: its identifier, content, display rule and duration.</summary>
public sealed class SplashScreen
{
    /// <summary>The splash screen identifier.</summary>
    public string? ScreenId { get; init; }

    /// <summary>The splash screen content, when present.</summary>
    public SplashScreenData? Data { get; init; }

    /// <summary>The display rule, when present.</summary>
    public SplashScreenRule? Rule { get; init; }

    /// <summary>How long the splash screen is shown, in milliseconds.</summary>
    public int? DurationMs { get; init; }

    /// <summary>Whether the device vibrates while the splash screen is shown.</summary>
    public bool? IsVibrationEnabled { get; init; }
}
