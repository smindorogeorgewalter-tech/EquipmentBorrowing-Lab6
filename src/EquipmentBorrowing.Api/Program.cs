using EquipmentBorrowing.Api;
using EquipmentBorrowing.Application.Interfaces;
using EquipmentBorrowing.Application.Services;
using EquipmentBorrowing.Infrastructure.Persistence;
using EquipmentBorrowing.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.Logging.AddConsole();

builder.Services.AddSingleton(CreateClock(builder.Configuration));
builder.Services.AddDbContext<EquipmentBorrowingDbContext>(options =>
    options.UseNpgsql(DatabaseConnection.ConnectionString));

builder.Services.AddScoped<IStudentRepository, EfStudentRepository>();
builder.Services.AddScoped<IEquipmentRepository, EfEquipmentRepository>();
builder.Services.AddScoped<IBorrowingRepository, EfBorrowingRepository>();
builder.Services.AddScoped<BorrowingQueries>();
builder.Services.AddScoped<IBorrowingReadRepository>(services =>
    services.GetRequiredService<BorrowingQueries>());
builder.Services.AddScoped<BorrowingRowLocker>();
builder.Services.AddScoped<BorrowEquipmentService>();
builder.Services.AddScoped<ReturnEquipmentService>();

var app = builder.Build();
app.UseMiddleware<ApiExceptionMiddleware>();
app.UseStatusCodePages(async context =>
{
    var response = context.HttpContext.Response;
    if (response.StatusCode is StatusCodes.Status404NotFound or StatusCodes.Status405MethodNotAllowed)
    {
        response.ContentType = "application/json; charset=utf-8";
        var error = response.StatusCode == StatusCodes.Status404NotFound
            ? new EquipmentBorrowing.Contracts.ApiError("not_found", "The requested route was not found.")
            : new EquipmentBorrowing.Contracts.ApiError("method_not_allowed", "This HTTP method is not supported for the requested route.");
        await response.WriteAsJsonAsync(error);
    }
});

app.MapGet("/healthz", () => Results.Ok(new { status = "ok" }));
app.MapGet("/openapi/v1.json", () =>
{
    var path = Path.Combine(AppContext.BaseDirectory, "openapi.json");
    return File.Exists(path)
        ? Results.File(path, "application/json; charset=utf-8")
        : Results.Problem("The OpenAPI document is missing from the API output.", statusCode: StatusCodes.Status500InternalServerError);
});
app.MapEquipmentBorrowingApi();
app.Run();

static TimeProvider CreateClock(IConfiguration configuration)
{
    var configuredDate = configuration["EQUIPMENTBORROWING_CLOCK_DATE"];
    if (string.IsNullOrWhiteSpace(configuredDate))
        return TimeProvider.System;

    if (!DateOnly.TryParseExact(configuredDate, "yyyy-MM-dd", out var date))
        throw new InvalidOperationException("EQUIPMENTBORROWING_CLOCK_DATE must use YYYY-MM-DD.");

    var local = DateTime.SpecifyKind(date.ToDateTime(TimeOnly.MinValue), DateTimeKind.Unspecified);
    var offset = TimeZoneInfo.Local.GetUtcOffset(local);
    var fixedUtc = new DateTimeOffset(local, offset).ToUniversalTime();
    return new FixedTimeProvider(fixedUtc);
}

internal sealed class FixedTimeProvider(DateTimeOffset fixedUtc) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => fixedUtc;
}

public partial class Program { }
