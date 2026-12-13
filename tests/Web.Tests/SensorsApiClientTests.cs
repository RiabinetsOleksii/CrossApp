using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Text;
using CrossApp.Contracts;
using Web.Contracts;
using Web.Services;
using Xunit;
namespace Web.Tests;
public sealed class SensorsApiClientTests
{
    private sealed class Stub(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => send(request, cancellationToken);
    }
    private static HttpClient Http(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send) =>
        new(new Stub(send)) { BaseAddress = new Uri("https://example.invalid/") };
    private static HttpResponseMessage Response(HttpStatusCode code, string json) => new(code)
    { Content = new StringContent(json, Encoding.UTF8, "application/json") };
    private const string Sensor = """{"id":"S-1","controllerId":"ESP","model":"DHT22","pingIntervalMs":1000,"location":null,"status":"New"}""";
    private static readonly SaveSensorRequest Request = new("ESP", "DHT22", 1000);
    [Fact] public async Task ListReadsEnvelopeAndSendsServerQuery()
    {
        using var http = Http((req, _) => {
            Assert.Equal(HttpMethod.Get, req.Method);
            Assert.Contains("page=2", req.RequestUri!.Query);
            Assert.Contains("search=IoT%20Lab", req.RequestUri.Query);
            Assert.Contains("sortBy=model&direction=desc", req.RequestUri.Query);
            return Task.FromResult(Response(HttpStatusCode.OK, "{\"items\":[" + Sensor + "],\"total\":21}"));
        });
        var result = await new SensorsApiClient(http).ListAsync(2, 20, "IoT Lab", "model", "desc");
        Assert.True(result.Ok); Assert.Equal(21, result.Value!.Total); Assert.Equal(SensorState.New, Assert.Single(result.Value.Items).Status);
    }
    [Fact] public async Task CreateUsesCamelCaseAndStringEnum()
    {
        using var http = Http(async (req, ct) => {
            Assert.Equal(HttpMethod.Post, req.Method);
            var json = await req.Content!.ReadAsStringAsync(ct);
            Assert.Contains("\"controllerId\":\"ESP\"", json); Assert.Contains("\"status\":\"New\"", json);
            return Response(HttpStatusCode.Created, Sensor);
        });
        var result = await new SensorsApiClient(http).CreateAsync(Request);
        Assert.True(result.Ok); Assert.Equal("S-1", result.Value!.Id); Assert.Equal(201, result.StatusCode);
    }
    [Fact] public async Task UpdateUsesPutAndId()
    {
        using var http = Http((req, _) => {
            Assert.Equal(HttpMethod.Put, req.Method); Assert.Equal("/api/sensors/S-1", req.RequestUri!.AbsolutePath);
            return Task.FromResult(Response(HttpStatusCode.OK, Sensor));
        });
        Assert.True((await new SensorsApiClient(http).UpdateAsync("S-1", Request)).Ok);
    }
    [Fact] public async Task BadRequestExposesFieldErrors()
    {
        using var http = Http((_, _) => Task.FromResult(Response(HttpStatusCode.BadRequest,
            """{"title":"Validation","errors":{"Location":["Required"]}}""")));
        var result = await new SensorsApiClient(http).CreateAsync(Request);
        Assert.False(result.Ok); Assert.Equal(400, result.StatusCode); Assert.Equal("Required", result.Errors!["Location"][0]);
    }
    [Fact] public async Task NotFoundIsAResult()
    {
        using var http = Http((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound)));
        var result = await new SensorsApiClient(http).FindAsync("missing");
        Assert.False(result.Ok); Assert.Equal(404, result.StatusCode);
    }
    [Fact] public async Task ConflictPreservesServerDetail()
    {
        using var http = Http((_, _) => Task.FromResult(Response(HttpStatusCode.Conflict, """{"detail":"domain rule"}""")));
        var result = await new SensorsApiClient(http).UpdateAsync("S-1", Request);
        Assert.False(result.Ok); Assert.Contains("domain rule", result.Message!);
    }
    [Fact] public async Task DeleteAccepts204WithoutBody()
    {
        using var http = Http((req, _) => { Assert.Equal(HttpMethod.Delete, req.Method); return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NoContent)); });
        Assert.True((await new SensorsApiClient(http).DeleteAsync("S-1")).Ok);
    }
    [Fact] public async Task NetworkFailureIsReadable()
    {
        using var http = Http((_, _) => throw new HttpRequestException("offline"));
        var result = await new SensorsApiClient(http).ListAsync(); Assert.False(result.Ok); Assert.Null(result.StatusCode);
    }
    [Fact] public async Task CancellationIsNotConvertedToNetworkError()
    {
        using var http = Http(async (_, ct) => { await Task.Delay(Timeout.Infinite, ct); return new HttpResponseMessage(HttpStatusCode.OK); });
        using var cts = new CancellationTokenSource();
        var task = new SensorsApiClient(http).ListAsync(ct: cts.Token); cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => { await task; });
    }
    [Fact] public void ClientFormHasDataAnnotationsButLeavesBusinessRulesOnApi()
    {
        var form = new SensorForm { PingIntervalMs = -1 }; var errors = new List<ValidationResult>();
        Assert.False(Validator.TryValidateObject(form, new ValidationContext(form), errors, true));
        Assert.Contains(errors, e => e.MemberNames.Contains(nameof(SensorForm.ControllerId)));
        Assert.Contains(errors, e => e.MemberNames.Contains(nameof(SensorForm.PingIntervalMs)));
        form.ControllerId = "ESP"; form.Model = "DHT22"; form.PingIntervalMs = 1000; form.Status = SensorState.Active;
        Assert.True(Validator.TryValidateObject(form, new ValidationContext(form), new List<ValidationResult>(), true));
    }
}
