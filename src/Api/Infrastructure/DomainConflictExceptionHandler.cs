using Core;
using Microsoft.AspNetCore.Diagnostics;

namespace Api.Infrastructure;

// Optional task #3: only domain-rule conflicts become HTTP 409.
public sealed class DomainConflictExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not DomainException domainException)
            return false;

        httpContext.Response.StatusCode = StatusCodes.Status409Conflict;
        await TypedResults.Problem(
            statusCode: StatusCodes.Status409Conflict,
            title: "Порушення доменного правила",
            detail: domainException.Message)
            .ExecuteAsync(httpContext);

        return true;
    }
}
