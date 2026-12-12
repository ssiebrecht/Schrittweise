using Schrittweise.Domain.Settings;

namespace Schrittweise.Web.Services;

/// <summary>Labels for the font size choices.</summary>
public static class FontSizes
{
    public static IReadOnlyList<FontSize> All { get; } = [FontSize.System, FontSize.Large, FontSize.ExtraLarge];

    /// <summary>"Wie im System" in the design: in a browser it follows the browser's font size.</summary>
    public static string Label(FontSize size) => size switch
    {
        FontSize.Large => "Groß",
        FontSize.ExtraLarge => "Sehr groß",
        _ => "Wie im Browser",
    };

    public static string? Note(FontSize size) =>
        size == FontSize.System ? "Folgt der Schriftgröße deines Browsers." : null;
}
