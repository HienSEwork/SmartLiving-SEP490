using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace SmartLiving.Api.Common.Localization;

/// <summary>Translates the <c>message</c> of a successful <see cref="ApiResponse{T}"/> when the client asked for English.</summary>
public sealed class LocalizeMessageFilter : IResultFilter
{
    public void OnResultExecuting(ResultExecutingContext context)
    {
        if (context.Result is ObjectResult { Value: ILocalizedMessage { Message: { } message } body } result
            && MessageLocalizer.WantsEnglish(context.HttpContext))
        {
            result.Value = body.WithMessage(MessageLocalizer.ToEnglish(message));
        }
    }

    public void OnResultExecuted(ResultExecutedContext context)
    {
    }
}
