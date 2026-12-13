using CrossApp.Contracts;
using FluentValidation;

namespace Api.Filters;

// Optional task #2: FluentValidation invoked by Minimal API endpoint filters.
public sealed class SensorValidationFilter(IValidator<SaveSensorRequest> validator) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var request = context.Arguments.OfType<SaveSensorRequest>().FirstOrDefault();
        if (request is null)
            return await next(context);

        var validation = await validator.ValidateAsync(request, context.HttpContext.RequestAborted);
        if (!validation.IsValid)
        {
            var errors = validation.Errors
                .GroupBy(f => f.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(f => f.ErrorMessage).ToArray());
            return TypedResults.ValidationProblem(errors);
        }

        return await next(context);
    }
}
