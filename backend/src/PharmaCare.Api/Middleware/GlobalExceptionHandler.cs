using System.Net;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using PharmaCare.Domain.Exceptions;

namespace PharmaCare.Api.Middleware;

/// <summary>
/// Converts domain and validation exceptions into RFC 7807 problem responses.
/// </summary>
public sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var problemDetails = Map(exception);

        httpContext.Response.StatusCode = problemDetails.Status ?? StatusCodes.Status500InternalServerError;

        if (httpContext.Response.StatusCode >= StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Unhandled exception for {Method} {Path}",
                httpContext.Request.Method, httpContext.Request.Path);
        }
        else
        {
            logger.LogInformation("Request rejected ({StatusCode}): {Message}",
                httpContext.Response.StatusCode, exception.Message);
        }

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = problemDetails,
        });
    }

    private static ProblemDetails Map(Exception exception) => exception switch
    {
        ValidationException validation => new ValidationProblemDetails(
            validation.Errors
                .GroupBy(failure => failure.PropertyName)
                .ToDictionary(
                    group => group.Key,
                    group => group.Select(failure => failure.ErrorMessage).ToArray()))
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "One or more validation errors occurred.",
        },

        NotFoundException => Problem(HttpStatusCode.NotFound, "Resource not found", exception.Message),
        ConflictException => Problem(HttpStatusCode.Conflict, "Conflict", exception.Message),
        BusinessRuleException => Problem(HttpStatusCode.UnprocessableEntity, "Request cannot be processed", exception.Message),
        ForbiddenException => Problem(HttpStatusCode.Forbidden, "Forbidden", exception.Message),
        ArgumentOutOfRangeException => Problem(HttpStatusCode.BadRequest, "Invalid argument", exception.Message),

        _ => Problem(
            HttpStatusCode.InternalServerError,
            "An unexpected error occurred",
            "Please try again later."),
    };

    private static ProblemDetails Problem(HttpStatusCode status, string title, string detail) => new()
    {
        Status = (int)status,
        Title = title,
        Detail = detail,
    };
}
