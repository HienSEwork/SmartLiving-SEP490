namespace SmartLiving.Api.Common;

/// <summary>Envelope of every successful response: <c>{ success, data, message }</c>.</summary>
public sealed record ApiResponse<T>(bool Success, T? Data, string? Message) : ILocalizedMessage
{
    object ILocalizedMessage.WithMessage(string? message) => this with { Message = message };
}

/// <summary>A response body whose <c>message</c> is translated for the requested language (see LocalizeMessageFilter).</summary>
public interface ILocalizedMessage
{
    string? Message { get; }

    object WithMessage(string? message);
}

public static class ApiResponse
{
    public static ApiResponse<T> Ok<T>(T data, string? message = null) => new(true, data, message);
}

/// <summary>Body of every failed response: <c>{ success: false, code, message, field }</c>.</summary>
public sealed record ErrorResponse(bool Success, string Code, string Message, string? Field)
{
    public static ErrorResponse From(string code, string message, string? field = null) => new(false, code, message, field);
}
