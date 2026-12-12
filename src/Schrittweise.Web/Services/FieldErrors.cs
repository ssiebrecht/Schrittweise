using ErrorOr;

namespace Schrittweise.Web.Services;

/// <summary>
/// Groups domain errors by field so forms can show them inline.
/// Error codes follow "Aggregate.Field.Reason", e.g. "Routine.Name.Required".
/// </summary>
public sealed class FieldErrors
{
    public static readonly FieldErrors None = new([]);

    private readonly Dictionary<string, string> _byField;

    private FieldErrors(Dictionary<string, string> byField) => _byField = byField;

    public bool Any => _byField.Count > 0;

    public string? this[string field] => _byField.GetValueOrDefault(field);

    public static FieldErrors From(IEnumerable<Error> errors)
    {
        var byField = new Dictionary<string, string>();
        foreach (var error in errors)
        {
            var parts = error.Code.Split('.');
            var field = parts.Length >= 3 ? parts[1] : "General";
            byField.TryAdd(field, error.Description);
        }

        return new FieldErrors(byField);
    }

    public bool Has(string field) => _byField.ContainsKey(field);
}
