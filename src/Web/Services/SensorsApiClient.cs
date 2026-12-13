using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CrossApp.Contracts;
using Web.Contracts;
namespace Web.Services;

public sealed class SensorsApiClient(HttpClient http)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    { Converters = { new JsonStringEnumConverter() } };
    private const string Path = "api/sensors";
    public Task<ApiResult<PagedSensorsResponse>> ListAsync(int page = 1, int pageSize = 20,
        string? search = null, string sortBy = "id", string direction = "asc", CancellationToken ct = default) =>
        Send<PagedSensorsResponse>(HttpMethod.Get, $"{Path}?page={page}&pageSize={pageSize}&search={Uri.EscapeDataString(search ?? "")}&sortBy={Uri.EscapeDataString(sortBy)}&direction={Uri.EscapeDataString(direction)}", null, true, ct);
    public Task<ApiResult<SensorDto>> FindAsync(string id, CancellationToken ct = default) =>
        Send<SensorDto>(HttpMethod.Get, $"{Path}/{Uri.EscapeDataString(id)}", null, true, ct);
    public Task<ApiResult<SensorDto>> CreateAsync(SaveSensorRequest model, CancellationToken ct = default) =>
        Send<SensorDto>(HttpMethod.Post, Path, model, true, ct);
    public Task<ApiResult<SensorDto>> UpdateAsync(string id, SaveSensorRequest model, CancellationToken ct = default) =>
        Send<SensorDto>(HttpMethod.Put, $"{Path}/{Uri.EscapeDataString(id)}", model, true, ct);
    public Task<ApiResult<object>> DeleteAsync(string id, CancellationToken ct = default) =>
        Send<object>(HttpMethod.Delete, $"{Path}/{Uri.EscapeDataString(id)}", null, false, ct);
    private async Task<ApiResult<T>> Send<T>(HttpMethod method, string url, object? body, bool expectBody, CancellationToken ct) where T : class
    {
        try
        {
            using var request = new HttpRequestMessage(method, url);
            if (body is not null) request.Content = JsonContent.Create(body, body.GetType(), options: Json);
            using var response = await http.SendAsync(request, ct);
            int status = (int)response.StatusCode;
            if (response.IsSuccessStatusCode)
            {
                if (!expectBody) return new(null, status);
                var value = await response.Content.ReadFromJsonAsync<T>(Json, ct);
                return value is null ? new(null, status, "Api повернув порожню відповідь.") : new(value, status);
            }
            ApiProblem? problem = null;
            try { problem = await response.Content.ReadFromJsonAsync<ApiProblem>(Json, ct); }
            catch (JsonException) { }
            catch (NotSupportedException) { }
            return response.StatusCode switch
            {
                HttpStatusCode.BadRequest => new(null, status, "Дані не пройшли перевірку (400).", problem?.Errors),
                HttpStatusCode.NotFound => new(null, status, "Сенсор не знайдено (404). Можливо, його видалили."),
                HttpStatusCode.Conflict => new(null, status, $"Конфлікт (409): {problem?.Detail ?? problem?.Title ?? "Порушення бізнес-правила."}"),
                _ => new(null, status, $"Api повернув помилку {status}.")
            };
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (OperationCanceledException) { return new(null, null, "Api не відповів вчасно. Спробуйте ще раз."); }
        catch (HttpRequestException) { return new(null, null, "Api недоступний. Перевірте, чи запущено src/Api."); }
        catch (JsonException) { return new(null, null, "Некоректна JSON-відповідь від Api."); }
        catch (NotSupportedException) { return new(null, null, "Непідтримуваний формат відповіді Api."); }
    }
}
