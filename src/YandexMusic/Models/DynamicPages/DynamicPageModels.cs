using System.Text.Json;
using System.Text.Json.Serialization;
using YandexMusic.Serialization;

namespace YandexMusic.Models.DynamicPages;

/// <summary>A DivKit layout payload: the card document and the templates it references.</summary>
public sealed class DivLayout
{
    /// <summary>The DivKit card document, when present.</summary>
    public IReadOnlyDictionary<string, JsonElement>? Card { get; init; }

    /// <summary>The DivKit templates used by the card, when present.</summary>
    public IReadOnlyDictionary<string, JsonElement>? Templates { get; init; }
}

/// <summary>An action attached to a dynamic page button or communication.</summary>
public sealed class DynamicPageAction
{
    /// <summary>The action identifier.</summary>
    public string? Id { get; init; }

    /// <summary>The action kind, for example a deeplink, a weblink or a close action.</summary>
    public string? Type { get; init; }

    /// <summary>The action payload, for example a link or a value.</summary>
    public string? Value { get; init; }

    /// <summary>The identifier of the communication the action belongs to.</summary>
    public string? CommunicationId { get; init; }
}

/// <summary>A button rendered inside a dynamic page or trigger content.</summary>
public sealed class DynamicPageButton
{
    /// <summary>The button label.</summary>
    public string? Text { get; init; }

    /// <summary>The label color, in HEX.</summary>
    public string? TextColor { get; init; }

    /// <summary>The button background color, in HEX.</summary>
    public string? Color { get; init; }

    /// <summary>The action performed when the button is pressed.</summary>
    public DynamicPageAction? Action { get; init; }
}

/// <summary>
/// The content of a dynamic page trigger or screen. Web anchors carry texts, colors and buttons;
/// mobile anchors carry a DivKit document in <see cref="Card"/> and <see cref="Templates"/>.
/// </summary>
public sealed class DynamicPageContent
{
    /// <summary>The content title.</summary>
    public string? Title { get; init; }

    /// <summary>The body text.</summary>
    public string? Text { get; init; }

    /// <summary>The title color, in HEX.</summary>
    public string? TitleColor { get; init; }

    /// <summary>The text color, in HEX.</summary>
    public string? TextColor { get; init; }

    /// <summary>The background image URL.</summary>
    public string? BgUrl { get; init; }

    /// <summary>The large background image URL.</summary>
    public string? BgUrlLarge { get; init; }

    /// <summary>The background color, in HEX.</summary>
    public string? BgColor { get; init; }

    /// <summary>The content image URL.</summary>
    public string? ImageUrl { get; init; }

    /// <summary>The logo image URL.</summary>
    public string? LogoUrl { get; init; }

    /// <summary>The buttons shown by the content.</summary>
    public IReadOnlyList<DynamicPageButton>? Buttons { get; init; }

    /// <summary>Whether the content is shown in a modal window. The API may send a boolean, a number or a string.</summary>
    [JsonConverter(typeof(FlexibleBoolConverter))]
    public bool? IsModal { get; init; }

    /// <summary>Whether the content casts a shadow. The API may send a boolean, a number or a string.</summary>
    [JsonConverter(typeof(FlexibleBoolConverter))]
    public bool? WithShadow { get; init; }

    /// <summary>The identifier of the action executed when the content is closed.</summary>
    public string? CloseActionId { get; init; }

    /// <summary>The disclaimer text shown with the content.</summary>
    public string? Disclaimer { get; init; }

    /// <summary>The disclaimer text color, in HEX.</summary>
    public string? DisclaimerColor { get; init; }

    /// <summary>The advertising disclaimer shown with the content.</summary>
    public string? AdvDisclaimer { get; init; }

    /// <summary>The DivKit card document, when the content uses DivKit markup.</summary>
    public IReadOnlyDictionary<string, JsonElement>? Card { get; init; }

    /// <summary>The DivKit templates used by the card, when present.</summary>
    public IReadOnlyDictionary<string, JsonElement>? Templates { get; init; }
}

/// <summary>A dynamic page returned as a DivKit screen description.</summary>
public sealed class DynamicPageScreen
{
    /// <summary>The layout kind of the screen.</summary>
    public string? Layout { get; init; }

    /// <summary>The DivKit layout payload, when present.</summary>
    public DivLayout? Div { get; init; }
}

/// <summary>Metadata controlling when and how a trigger is presented.</summary>
public sealed class DynamicPageTriggerMeta
{
    /// <summary>Where the trigger is shown in the web version, when present.</summary>
    public string? NotificationId { get; init; }

    /// <summary>The kind of UI used to present the trigger.</summary>
    public string? UiType { get; init; }

    /// <summary>Whether a dot indicator is shown on the tab.</summary>
    public bool? HasTabDot { get; init; }

    /// <summary>The moment from which the trigger may be shown, when set.</summary>
    public int? ShowAfter { get; init; }

    /// <summary>The moment until which the trigger may be shown, when set.</summary>
    public int? ShowBefore { get; init; }

    /// <summary>The delay before showing the My Vibe launch communication, in milliseconds.</summary>
    public string? MyVibeLaunchCommunicationDelayMs { get; init; }

    /// <summary>Whether the communication is shown only once.</summary>
    public bool? IsOneTimeCommunication { get; init; }

    /// <summary>The raw communication settings, when present.</summary>
    public IReadOnlyDictionary<string, JsonElement>? MissionControl { get; init; }
}

/// <summary>A single dynamic page trigger delivered for an anchor.</summary>
public sealed class DynamicPageTrigger
{
    /// <summary>The identifier of the screen the trigger leads to.</summary>
    public string? ScreenId { get; init; }

    /// <summary>The feedback token echoed back when the trigger is shown or acted on.</summary>
    public string? FeedbackToken { get; init; }

    /// <summary>The identifier of the anchor the trigger belongs to.</summary>
    public string? AnchorId { get; init; }

    /// <summary>The trigger content delivered in the <c>data</c> field, when present.</summary>
    public DynamicPageContent? Data { get; init; }

    /// <summary>The trigger DivKit content delivered in the <c>div</c> field, when present.</summary>
    public DynamicPageContent? Div { get; init; }

    /// <summary>Presentation metadata of the trigger, when present.</summary>
    public DynamicPageTriggerMeta? Meta { get; init; }
}

/// <summary>The triggers of one dynamic page anchor.</summary>
public sealed class DynamicPageAnchor
{
    /// <summary>The anchor identifier.</summary>
    public string? AnchorId { get; init; }

    /// <summary>The triggers registered for the anchor.</summary>
    public IReadOnlyList<DynamicPageTrigger>? Triggers { get; init; }
}

/// <summary>The polling result: the anchors with their current triggers.</summary>
public sealed class DynamicPageTriggers
{
    /// <summary>The anchors returned by the server.</summary>
    public IReadOnlyList<DynamicPageAnchor>? Triggers { get; init; }
}
