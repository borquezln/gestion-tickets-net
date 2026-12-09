using GestionTickets.Api.Contracts;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace GestionTickets.Api.Middleware;

/// <summary>
/// Ensures every unhandled error and status-only response uses the canonical
/// API error contract instead of the framework defaults.
/// </summary>
public sealed class ApiErrorHandlingMiddleware(
    RequestDelegate next,
    ILogger<ApiErrorHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);

            if (ShouldWriteError(context))
            {
                PrepareEmptyResponse(context);
                await ApiErrorFactory.WriteAsync(
                    context,
                    ApiErrorFactory.FromStatus(context, context.Response.StatusCode));
            }
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            throw;
        }
        catch (BadHttpRequestException exception)
        {
            logger.LogWarning(
                exception,
                "Solicitud rechazada por el framework con estado {StatusCode}.",
                exception.StatusCode);

            if (context.Response.HasStarted)
            {
                throw;
            }

            var status = exception.StatusCode is >= 400 and <= 599
                ? exception.StatusCode
                : StatusCodes.Status400BadRequest;

            PrepareEmptyResponse(context);
            await ApiErrorFactory.WriteAsync(
                context,
                ApiErrorFactory.FromStatus(context, status));
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Excepción no controlada al procesar la solicitud.");

            if (context.Response.HasStarted)
            {
                throw;
            }

            PrepareEmptyResponse(context);
            await ApiErrorFactory.WriteAsync(
                context,
                ApiErrorFactory.FromStatus(
                    context,
                    StatusCodes.Status500InternalServerError));
        }
    }

    private static bool ShouldWriteError(HttpContext context) =>
        context.Response.StatusCode >= StatusCodes.Status400BadRequest
        && !context.Response.HasStarted
        && context.Response.ContentLength is null or 0
        && string.IsNullOrEmpty(context.Response.ContentType);

    private static void PrepareEmptyResponse(HttpContext context)
    {
        context.Response.ContentLength = null;
        context.Response.ContentType = null;
    }
}
