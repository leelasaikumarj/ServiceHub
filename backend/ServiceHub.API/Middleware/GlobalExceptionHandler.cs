using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using ServiceHub.Application.Catalogue;
using ServiceHub.Application.ServiceRequests;
using ServiceHub.Application.Quotations;

namespace ServiceHub.API.Middleware;

public sealed class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is CatalogueException catalogueException)
        {
            httpContext.Response.StatusCode = catalogueException.StatusCode;
            await httpContext.Response.WriteAsJsonAsync(new ProblemDetails
            {
                Status = catalogueException.StatusCode,
                Title = catalogueException.Message
            }, cancellationToken);
            return true;
        }

        if (exception is ServiceRequestException serviceRequestException)
        {
            httpContext.Response.StatusCode = serviceRequestException.StatusCode;
            await httpContext.Response.WriteAsJsonAsync(new ProblemDetails
            {
                Status = serviceRequestException.StatusCode,
                Title = serviceRequestException.Message
            }, cancellationToken);
            return true;
        }

        if (exception is QuotationException quotationException)
        {
            httpContext.Response.StatusCode = quotationException.StatusCode;
            await httpContext.Response.WriteAsJsonAsync(new ProblemDetails
            {
                Status = quotationException.StatusCode,
                Title = quotationException.Message
            }, cancellationToken);
            return true;
        }

        logger.LogError(
            exception,
            "Unhandled exception for {Method} {Path}",
            httpContext.Request.Method,
            httpContext.Request.Path);

        var problemDetails = new ProblemDetails
        {
            Status = StatusCodes.Status500InternalServerError,
            Title = "An unexpected error occurred.",
            Type = "https://tools.ietf.org/html/rfc7231#section-6.6.1"
        };

        httpContext.Response.StatusCode = problemDetails.Status.Value;
        await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);
        return true;
    }
}
