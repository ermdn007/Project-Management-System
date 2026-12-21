using System.Reflection;
using System.Text.Json.Serialization;

namespace Backend.Common;

/// <summary>
/// Standard error response body: machine-readable code, short English fallback message and optional
/// interpolation arguments. Null optional fields are omitted from the serialized JSON.
/// </summary>
public sealed record ApiErrorBody(string Code, string Message)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyDictionary<string, object?>? Args { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string[]? Fields { get; init; }

    public static ApiErrorBody Create(string code, string message, object? args = null) =>
        new(code, message) { Args = ToArgsDictionary(args) };

    public static ApiErrorBody FromValidation(ValidationException exception) =>
        new(exception.Code, exception.Message) { Args = exception.Args };

    public static IReadOnlyDictionary<string, object?>? ToArgsDictionary(object? args)
    {
        if (args is null)
        {
            return null;
        }

        if (args is IReadOnlyDictionary<string, object?> readOnly)
        {
            return readOnly;
        }

        if (args is IDictionary<string, object?> dictionary)
        {
            return new Dictionary<string, object?>(dictionary);
        }

        var result = new Dictionary<string, object?>();
        foreach (var property in args.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            result[property.Name] = property.GetValue(args);
        }

        return result;
    }
}
