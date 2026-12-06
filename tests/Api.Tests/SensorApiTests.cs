using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Api.Infrastructure;
using Core.Abstractions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace Api.Tests;

public sealed class SensorApiTests
{
    private sealed class IsolatedApiFactory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<ISensorStore>();
                services.RemoveAll<IAsyncSensorStore>();
                services.RemoveAll<SynchronizedSensorStore>();
                services.AddSingleton<SynchronizedSensorStore>();
                services.AddSingleton<ISensorStore>(sp => sp.GetRequiredService<SynchronizedSensorStore>());
                services.AddSingleton<IAsyncSensorStore>(sp => sp.GetRequiredService<SynchronizedSensorStore>());
            });
        }
    }

    private static object ValidSensor(string model = "DHT22", string status = "New", string? location = null) =>
        new { controllerId = "ESP-DEMO", model, pingIntervalMs = 1000, location, status };

    [Fact]
    public async Task Post_Returns201_WithLocation_AndGetReturns200()
    {
        using var factory = new IsolatedApiFactory();
        using var client = factory.CreateClient();

        using var created = await client.PostAsJsonAsync("/api/sensors", ValidSensor());
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var location = created.Headers.Location;
        Assert.NotNull(location);
        Assert.StartsWith("/api/sensors/", location.OriginalString);

        using var fetched = await client.GetAsync(location);
        Assert.Equal(HttpStatusCode.OK, fetched.StatusCode);
        using var json = JsonDocument.Parse(await fetched.Content.ReadAsStringAsync());
        Assert.Equal("DHT22", json.RootElement.GetProperty("model").GetString());
        Assert.Equal("ESP-DEMO", json.RootElement.GetProperty("controllerId").GetString());
        Assert.Equal("New", json.RootElement.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Crud_CreateReadUpdateDelete_Then404()
    {
        using var factory = new IsolatedApiFactory();
        using var client = factory.CreateClient();
        using var created = await client.PostAsJsonAsync("/api/sensors", ValidSensor());
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var location = created.Headers.Location!;

        using var updated = await client.PutAsJsonAsync(location,
            ValidSensor("HC-SR04", "Active", "IoT Lab"));
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);

        using var changed = await client.GetAsync(location);
        using var json = JsonDocument.Parse(await changed.Content.ReadAsStringAsync());
        Assert.Equal("HC-SR04", json.RootElement.GetProperty("model").GetString());
        Assert.Equal("Active", json.RootElement.GetProperty("status").GetString());

        using var deleted = await client.DeleteAsync(location);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        using var missing = await client.GetAsync(location);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task InvalidPost_Returns400_WithFieldErrors()
    {
        using var factory = new IsolatedApiFactory();
        using var client = factory.CreateClient();
        using var response = await client.PostAsJsonAsync("/api/sensors",
            new { controllerId = "", model = "", pingIntervalMs = -1 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var errors = json.RootElement.GetProperty("errors");
        Assert.True(errors.TryGetProperty("ControllerId", out _));
        Assert.True(errors.TryGetProperty("Model", out _));
        Assert.True(errors.TryGetProperty("PingIntervalMs", out _));
    }

    [Fact]
    public async Task InvalidPut_Returns400_AndDoesNotChangeRecord()
    {
        using var factory = new IsolatedApiFactory();
        using var client = factory.CreateClient();
        using var created = await client.PostAsJsonAsync("/api/sensors", ValidSensor());
        var location = created.Headers.Location!;

        using var updated = await client.PutAsJsonAsync(location, ValidSensor("", "Active", "IoT Lab"));
        Assert.Equal(HttpStatusCode.BadRequest, updated.StatusCode);
        using var unchanged = await client.GetAsync(location);
        using var json = JsonDocument.Parse(await unchanged.Content.ReadAsStringAsync());
        Assert.Equal("DHT22", json.RootElement.GetProperty("model").GetString());
    }

    [Fact]
    public async Task BadJsonAndEmptyBody_Return400_Not500()
    {
        using var factory = new IsolatedApiFactory();
        using var client = factory.CreateClient();
        using var wrong = await client.PostAsJsonAsync("/api/sensors",
            new { controllerId = "ESP", model = "DHT22", pingIntervalMs = "abc" });
        Assert.Equal(HttpStatusCode.BadRequest, wrong.StatusCode);

        using var empty = await client.PostAsync("/api/sensors",
            new System.Net.Http.StringContent("", System.Text.Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);
    }

    [Fact]
    public async Task Pagination_ReturnsFilteredTotalAndItems()
    {
        using var factory = new IsolatedApiFactory();
        using var client = factory.CreateClient();
        using var a = await client.PostAsJsonAsync("/api/sensors", ValidSensor("DHT22"));
        using var b = await client.PostAsJsonAsync("/api/sensors", ValidSensor("HC-SR04"));
        Assert.Equal(HttpStatusCode.Created, a.StatusCode);
        Assert.Equal(HttpStatusCode.Created, b.StatusCode);

        using var response = await client.GetAsync("/api/sensors?page=1&pageSize=1&search=DHT22");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(1, json.RootElement.GetProperty("total").GetInt32());
        Assert.Single(json.RootElement.GetProperty("items").EnumerateArray());

        using var invalid = await client.GetAsync("/api/sensors?page=0&pageSize=200");
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
    }

    [Fact]
    public async Task ForbiddenDomainTransition_MapsTo409ProblemDetails()
    {
        using var factory = new IsolatedApiFactory();
        using var client = factory.CreateClient();
        using var created = await client.PostAsJsonAsync("/api/sensors",
            ValidSensor("DHT22", "Broken", "Workshop"));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        using var conflict = await client.PutAsJsonAsync(created.Headers.Location!,
            ValidSensor("DHT22", "New"));
        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
        using var json = JsonDocument.Parse(await conflict.Content.ReadAsStringAsync());
        Assert.Equal(409, json.RootElement.GetProperty("status").GetInt32());
        Assert.DoesNotContain("StackTrace", await conflict.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task OpenApiAndScalar_AreAvailableInDevelopment()
    {
        using var factory = new IsolatedApiFactory();
        using var client = factory.CreateClient();
        using var openApi = await client.GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.OK, openApi.StatusCode);
        var json = await openApi.Content.ReadAsStringAsync();
        Assert.Contains("/api/sensors", json);

        using var scalar = await client.GetAsync("/scalar/v1");
        Assert.Equal(HttpStatusCode.OK, scalar.StatusCode);
    }
    [Fact]
    public async Task OpenApiAndScalar_AreHiddenInProduction()
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.UseEnvironment("Production"));
        using var client = factory.CreateClient();
        using var openApi = await client.GetAsync("/openapi/v1.json");
        using var scalar = await client.GetAsync("/scalar/v1");
        Assert.Equal(HttpStatusCode.NotFound, openApi.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, scalar.StatusCode);
    }

}
