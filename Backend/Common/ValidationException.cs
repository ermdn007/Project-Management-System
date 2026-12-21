namespace Backend.Common;

public class ValidationException(string code, string message, object? args = null) : Exception(message)
{
    public string Code { get; } = code;

    public IReadOnlyDictionary<string, object?>? Args { get; } = ApiErrorBody.ToArgsDictionary(args);
}
