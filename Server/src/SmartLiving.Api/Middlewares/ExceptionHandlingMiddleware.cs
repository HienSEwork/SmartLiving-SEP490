using SmartLiving.Api.Common;
using SmartLiving.Api.Common.Localization;
using SmartLiving.Domain.Exceptions;

namespace SmartLiving.Api.Middlewares;

/// <summary>
/// Turns a <see cref="BusinessException"/> thrown by the BLL into <c>{ success: false, code, message, field }</c>
/// with the matching status code; any other exception becomes a logged 500 without internal details.
/// </summary>
public sealed partial class ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (BusinessException exception) when (!context.Response.HasStarted)
        {
            context.Response.StatusCode = exception.Kind switch
            {
                ErrorKind.Validation => StatusCodes.Status400BadRequest,
                ErrorKind.Unauthorized => StatusCodes.Status401Unauthorized,
                ErrorKind.Forbidden => StatusCodes.Status403Forbidden,
                ErrorKind.NotFound => StatusCodes.Status404NotFound,
                ErrorKind.Conflict => StatusCodes.Status409Conflict,
                _ => StatusCodes.Status400BadRequest,
            };
            await context.Response.WriteAsJsonAsync(ErrorResponse.From(exception.Code,
                MessageLocalizer.Localize(exception.Message, context)!, exception.Field));
        }
        catch (Exception exception) when (exception is not OperationCanceledException && !context.Response.HasStarted)
        {
            LogUnhandled(logger, exception, context.Request.Method, context.Request.Path);
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            await context.Response.WriteAsJsonAsync(ErrorResponse.From("INTERNAL_ERROR",
                MessageLocalizer.Localize("Đã có lỗi xảy ra. Vui lòng thử lại sau.", context)!));
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Unhandled exception for {Method} {Path}.")]
    private static partial void LogUnhandled(ILogger logger, Exception exception, string method, string path);
}
