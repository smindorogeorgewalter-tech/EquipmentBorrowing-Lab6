using System.Text.Json;
using EquipmentBorrowing.Contracts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace EquipmentBorrowing.Api;

internal sealed class ApiExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ApiExceptionMiddleware> _logger;

    public ApiExceptionMiddleware(RequestDelegate next, ILogger<ApiExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (BadHttpRequestException ex)
        {
            await WriteErrorAsync(context, StatusCodes.Status400BadRequest,
                new ApiError("invalid_request", "The request could not be read. Check its JSON and route values."));
            _logger.LogInformation("Rejected malformed HTTP request: {Message}", ex.Message);
        }
        catch (JsonException ex)
        {
            await WriteErrorAsync(context, StatusCodes.Status400BadRequest,
                new ApiError("invalid_json", "The request body must contain valid JSON with the documented field types."));
            _logger.LogInformation("Rejected malformed JSON request: {Message}", ex.Message);
        }
        catch (PostgresException ex) when (ex.SqlState is PostgresErrorCodes.UniqueViolation
            or PostgresErrorCodes.CheckViolation or PostgresErrorCodes.ForeignKeyViolation
            or PostgresErrorCodes.ExclusionViolation or PostgresErrorCodes.SerializationFailure)
        {
            _logger.LogInformation("Database constraint rejected request: SQL state {SqlState}", ex.SqlState);
            await WriteErrorAsync(context, StatusCodes.Status409Conflict,
                new ApiError("conflict", "The requested change conflicts with current data. Refresh and try again."));
        }
        catch (DbUpdateException ex) when (FindPostgresException(ex) is { SqlState: var state }
            && state is PostgresErrorCodes.UniqueViolation or PostgresErrorCodes.CheckViolation
                or PostgresErrorCodes.ForeignKeyViolation or PostgresErrorCodes.ExclusionViolation
                or PostgresErrorCodes.SerializationFailure)
        {
            _logger.LogInformation("Database constraint rejected request.");
            await WriteErrorAsync(context, StatusCodes.Status409Conflict,
                new ApiError("conflict", "The requested change conflicts with current data. Refresh and try again."));
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // A disconnected caller has no reliable response. In particular, the mutation outcome may be unknown.
            _logger.LogInformation("Request was cancelled after the client disconnected.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled API request failure for {Path}", context.Request.Path);
            if (!context.Response.HasStarted)
            {
                await WriteErrorAsync(context, StatusCodes.Status500InternalServerError,
                    new ApiError("server_error", "The server could not complete the request. Check service health and logs."));
            }
        }
    }

    private static async Task WriteErrorAsync(HttpContext context, int statusCode, ApiError error)
    {
        if (context.Response.HasStarted)
            return;

        context.Response.Clear();
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json; charset=utf-8";
        await context.Response.WriteAsJsonAsync(error, JsonSerializerOptions.Web);
    }

    private static PostgresException? FindPostgresException(Exception exception)
    {
        for (var current = exception; current is not null; current = current.InnerException)
            if (current is PostgresException postgres) return postgres;
        return null;
    }
}
