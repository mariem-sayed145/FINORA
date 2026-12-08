namespace ERP.API.Middleware;

/// <summary>Creates and propagates a request correlation identifier without trusting arbitrary values.</summary>
public sealed class CorrelationIdMiddleware(RequestDelegate next)
{
    private const string HeaderName = "X-Correlation-Id";

    /// <summary>Sets the validated correlation id on the request and response.</summary>
    /// <param name="context">Current HTTP request context.</param>
    /// <returns>The next middleware task.</returns>
    public async Task InvokeAsync(HttpContext context)
    {
        var supplied = context.Request.Headers[HeaderName].ToString();
        var correlationId = Guid.TryParse(supplied, out var parsed)
            ? parsed.ToString("D")
            : Guid.NewGuid().ToString("D");

        context.TraceIdentifier = correlationId;
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderName] = correlationId;
            return Task.CompletedTask;
        });

        await next(context);
    }
}
