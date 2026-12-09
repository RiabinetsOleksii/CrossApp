using System.Text.Json.Serialization;
using Api.Contracts;
using Api.Endpoints;
using Api.Filters;
using Api.Infrastructure;
using Core.Abstractions;
using FluentValidation;
using Infrastructure;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<InvalidJsonExceptionHandler>();
builder.Services.AddExceptionHandler<DomainConflictExceptionHandler>();
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Lab11: persistent SQLite replaces the Lab10 in-memory singleton.
// DbContext and store are scoped per HTTP request, because DbContext is not thread safe.
var sqliteConnectionString = SqliteConnectionPath.Resolve(
    builder.Configuration.GetConnectionString("AppDb"),
    builder.Environment.ContentRootPath);
builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite(sqliteConnectionString));
builder.Services.AddScoped<EfSensorStore>();
builder.Services.AddScoped<ISensorStore>(sp => sp.GetRequiredService<EfSensorStore>());
builder.Services.AddScoped<IAsyncSensorStore>(sp => sp.GetRequiredService<EfSensorStore>());
builder.Services.AddSingleton<IValidator<SaveSensorRequest>, SaveSensorRequestValidator>();

var app = builder.Build();

// Schema changes are applied via dotnet ef database update, not EnsureCreated.
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.MapGet("/health", () => TypedResults.Ok(new { status = "ok" }))
    .WithTags("Health");

// Lab10 routes, request/response DTOs, and HTTP status codes are unchanged.
app.MapSensorEndpoints();
app.Run();

public partial class Program { }
