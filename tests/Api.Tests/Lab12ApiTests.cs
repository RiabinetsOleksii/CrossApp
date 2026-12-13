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
public sealed class Lab12ApiTests
{
    private sealed class Factory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.ConfigureTestServices(services => {
                services.RemoveAll<ISensorStore>(); services.RemoveAll<IAsyncSensorStore>(); services.RemoveAll<SynchronizedSensorStore>();
                services.AddSingleton<SynchronizedSensorStore>();
                services.AddSingleton<ISensorStore>(sp => sp.GetRequiredService<SynchronizedSensorStore>());
                services.AddSingleton<IAsyncSensorStore>(sp => sp.GetRequiredService<SynchronizedSensorStore>());
            });
        }
    }
    [Fact] public async Task SearchAndSortOccurBeforePaging()
    {
        using var factory = new Factory(); using var http = factory.CreateClient();
        foreach (var model in new[] { "ZZZ", "AAA", "MMM" })
        {
            using var created = await http.PostAsJsonAsync("/api/sensors", new { controllerId = "ESP-SORT", model, pingIntervalMs = 1000, status = "New" });
            Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        }
        using var response = await http.GetAsync("/api/sensors?search=ESP-SORT&sortBy=model&direction=desc&page=2&pageSize=1");
        response.EnsureSuccessStatusCode(); using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(3, json.RootElement.GetProperty("total").GetInt32());
        Assert.Equal("MMM", json.RootElement.GetProperty("items")[0].GetProperty("model").GetString());
        using var invalid = await http.GetAsync("/api/sensors?sortBy=unknown"); Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
    }
    [Fact] public async Task CorsAllowsConfiguredOriginOnly()
    {
        using var factory = new Factory(); using var http = factory.CreateClient();
        using var req = new HttpRequestMessage(HttpMethod.Options, "/api/sensors");
        req.Headers.Add("Origin", "http://localhost:5090"); req.Headers.Add("Access-Control-Request-Method", "POST"); req.Headers.Add("Access-Control-Request-Headers", "content-type");
        using var allowed = await http.SendAsync(req);
        Assert.Equal(HttpStatusCode.NoContent, allowed.StatusCode);
        Assert.Equal("http://localhost:5090", Assert.Single(allowed.Headers.GetValues("Access-Control-Allow-Origin")));
        using var bad = new HttpRequestMessage(HttpMethod.Get, "/api/sensors"); bad.Headers.Add("Origin", "https://example.invalid");
        using var denied = await http.SendAsync(bad); Assert.False(denied.Headers.Contains("Access-Control-Allow-Origin"));
    }
}
