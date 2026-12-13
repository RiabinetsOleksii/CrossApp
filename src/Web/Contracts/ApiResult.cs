namespace Web.Contracts;
public sealed record ApiResult<T>(T? Value, int? StatusCode, string? Message = null,
    Dictionary<string, string[]>? Errors = null)
{
    public bool Ok => StatusCode is >= 200 and < 300 && Message is null;
}
