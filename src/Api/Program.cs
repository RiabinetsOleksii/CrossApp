using System.Text.Json.Serialization;
using Api.Contracts;
using Api.Endpoints;
using Api.Filters;
using Api.Infrastructure;
using Core.Abstractions;
using FluentValidation;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<InvalidJsonExceptionHandler>();
builder.Services.AddExceptionHandler<DomainConflictExceptionHandler>();
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Singleton is safe because the adapter locks every store operation.
builder.Services.AddSingleton<SynchronizedSensorStore>();
builder.Services.AddSingleton<ISensorStore>(sp => sp.GetRequiredService<SynchronizedSensorStore>());
builder.Services.AddSingleton<IAsyncSensorStore>(sp => sp.GetRequiredService<SynchronizedSensorStore>());
builder.Services.AddSingleton<IValidator<SaveSensorRequest>, SaveSensorRequestValidator>();

var app = builder.Build();

// Unexpected exceptions become generic ProblemDetails without stack traces.
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.MapGet("/health", () => TypedResults.Ok(new { status = "ok" }))
    .WithTags("Health");

app.MapSensorEndpoints();
app.Run();

// The integration-test host uses WebApplicationFactory<Program>.
public partial class Program { }
