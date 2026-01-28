using System.Net;
using System.Text.Json;

namespace Qms.Api.Middleware;

public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task Invoke(HttpContext ctx)
    {
        try
        {
            await _next(ctx);
        }
        catch (OperationCanceledException) when (ctx.RequestAborted.IsCancellationRequested)
        {
            // client cancelled; no noise
        }
        catch (Exception ex)
        {
            var traceId = ctx.TraceIdentifier;
            _logger.LogError(ex, "Unhandled exception. TraceId={TraceId}", traceId);

            ctx.Response.ContentType = "application/problem+json";
            ctx.Response.StatusCode = (int)HttpStatusCode.InternalServerError;

            var payload = new
            {
                type = "https://httpstatuses.com/500",
                title = "Unexpected error",
                status = 500,
                traceId
            };

            await ctx.Response.WriteAsync(JsonSerializer.Serialize(payload));
        }
    }
}
