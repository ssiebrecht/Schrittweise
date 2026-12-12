using ErrorOr;

namespace Schrittweise.Domain.Settings;

public static class SettingsErrors
{
    public static Error InvalidOption(string field) =>
        Error.Validation($"Settings.{field}.Invalid", "Dieser Wert ist nicht möglich.");
}
