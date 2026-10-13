namespace SmartLiving.Domain.Exceptions;

/// <summary>Category of a business failure; the API layer maps it to an HTTP status code.</summary>
public enum ErrorKind
{
    Validation,     // 400
    Unauthorized,   // 401
    Forbidden,      // 403
    NotFound,       // 404
    Conflict,       // 409
}

/// <summary>
/// Expected failure of a use case (invalid input, missing record, rule violated). <see cref="Code"/> follows the
/// Report 3 message list where one exists (MSG02, MSG04, …). Anything else is an unexpected 500.
/// </summary>
public class BusinessException(ErrorKind kind, string code, string message, string? field = null) : Exception(message)
{
    public ErrorKind Kind { get; } = kind;
    public string Code { get; } = code;
    public string? Field { get; } = field;

    public static BusinessException NotFound(string what) =>
        new(ErrorKind.NotFound, "NOT_FOUND", $"The {what} was not found.");
}
