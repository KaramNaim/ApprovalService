using System.Text.Json;
using ApprovalService.Domain.Models;
using ApprovalService.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace ApprovalService.Api.Common.Middleware;

public class IdempotencyMiddleware
{
    private const string IdempotencyKeyHeader = "Idempotency-Key";
    private readonly RequestDelegate _next;
    private readonly ILogger<IdempotencyMiddleware> _logger;

    public IdempotencyMiddleware(RequestDelegate next, ILogger<IdempotencyMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (!IsWriteMethod(context.Request.Method))
        {
            await _next(context);
            return;
        }

        if (!context.Request.Headers.TryGetValue(IdempotencyKeyHeader, out var keyValue)
            || string.IsNullOrWhiteSpace(keyValue))
        {
            await _next(context);
            return;
        }

        var idempotencyKey = keyValue.ToString().Trim();
        if (idempotencyKey.Length > 128)
        {
            context.Response.StatusCode = 400;
            await context.Response.WriteAsJsonAsync(new { error = "Idempotency-Key must not exceed 128 characters." });
            return;
        }

        var dbContext = context.RequestServices.GetRequiredService<AppDbContext>();

        // Check for existing record
        var existing = await dbContext.IdempotencyRecords
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Key == idempotencyKey);

        if (existing != null)
        {
            if (existing.ExpiresAt < DateTime.UtcNow)
            {
                // Expired — remove and process normally
                dbContext.IdempotencyRecords.Remove(existing);
                await dbContext.SaveChangesAsync();
            }
            else
            {
                // Return cached response
                _logger.LogInformation("Idempotency cache hit for key {IdempotencyKey}", idempotencyKey);
                context.Response.StatusCode = existing.StatusCode;
                context.Response.ContentType = "application/json";
                if (!string.IsNullOrEmpty(existing.ResponseBody))
                    await context.Response.WriteAsync(existing.ResponseBody);
                return;
            }
        }

        // Capture the response
        var originalBody = context.Response.Body;
        using var memoryStream = new MemoryStream();
        context.Response.Body = memoryStream;

        await _next(context);

        memoryStream.Seek(0, SeekOrigin.Begin);
        var responseBody = await new StreamReader(memoryStream).ReadToEndAsync();

        // Store idempotency record
        var expiresAt = DateTime.UtcNow.AddHours(24);
        var record = new IdempotencyRecord
        {
            Key = idempotencyKey,
            StatusCode = context.Response.StatusCode,
            ResponseBody = responseBody,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = expiresAt
        };

        try
        {
            await dbContext.IdempotencyRecords.AddAsync(record);
            await dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Concurrent duplicate insert — safe to ignore, first write wins
            _logger.LogDebug("Idempotency record already exists for key {IdempotencyKey}", idempotencyKey);
        }

        // Write response to original stream
        memoryStream.Seek(0, SeekOrigin.Begin);
        await memoryStream.CopyToAsync(originalBody);
        context.Response.Body = originalBody;
    }

    private static bool IsWriteMethod(string method) =>
        method is "POST" or "PUT" or "PATCH";
}
