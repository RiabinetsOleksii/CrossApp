using Microsoft.AspNetCore.Diagnostics;

namespace Api.Infrastructure;

// Maps malformed JSON / empty request bodies to a structured 400 response.
public sealed class InvalidJsonExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not BadHttpRequestException badRequest ||
            badRequest.StatusCode != StatusCodes.Status400BadRequest)
            return false;

        await TypedResults.ValidationProblem(new Dictionary<string, string[]>
        {
            ["body"] = ["Invalid JSON, missing request body, or an incorrect field type."]
        }).ExecuteAsync(context);
        return true;
    }
}