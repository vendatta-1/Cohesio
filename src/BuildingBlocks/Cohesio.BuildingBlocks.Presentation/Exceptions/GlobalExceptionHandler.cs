using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Exceptions;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace Cohesio.BuildingBlocks.Presentation.Exceptions;

/// <summary>
/// Global ASP.NET Core <see cref="IExceptionHandler"/> translating unhandled domain, application, validation,
/// and infrastructure exceptions into consistent RFC 7807 <see cref="ProblemDetails"/> responses
/// without exposing stack traces, credentials, or internal database details.
/// </summary>
public sealed class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    /// <inheritdoc />
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, code, title, detail, validationErrors) = MapException(exception);

        if (statusCode >= StatusCodes.Status500InternalServerError)
        {
            logger.LogError(
                exception,
                "Unhandled exception on {Method} {Path} (TraceId: {TraceId}).",
                httpContext.Request.Method,
                httpContext.Request.Path,
                httpContext.TraceIdentifier);
        }
        else
        {
            logger.LogWarning(
                exception,
                "Handled {ExceptionType} ({ErrorCode}) on {Method} {Path} (TraceId: {TraceId}).",
                exception.GetType().Name,
                code,
                httpContext.Request.Method,
                httpContext.Request.Path,
                httpContext.TraceIdentifier);
        }

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path
        };

        problemDetails.Extensions["code"] = code;
        problemDetails.Extensions["traceId"] = httpContext.TraceIdentifier;

        if (validationErrors is not null)
            problemDetails.Extensions["errors"] = validationErrors;

        httpContext.Response.StatusCode = statusCode;
        await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);
        return true;
    }

    private static (int StatusCode, string Code, string Title, string Detail, IDictionary<string, string[]>? Errors) MapException(
        Exception exception)
    {
        return exception switch
        {
            ValidationException validationException => (
                StatusCodes.Status400BadRequest,
                "VALIDATION_FAILED",
                "One or more validation errors occurred.",
                "See the errors property for details.",
                validationException.Errors
                    .GroupBy(e => e.PropertyName)
                    .ToDictionary(
                        g => g.Key,
                        g => g.Select(e => e.ErrorMessage).Distinct().ToArray())),

            DomainRuleViolationException ruleViolation => (
                StatusCodes.Status422UnprocessableEntity,
                "OPERATION_NOT_ALLOWED",
                "Operation violates a domain business rule.",
                ruleViolation.Message,
                null),

            DomainException domainException => (
                StatusCodes.Status409Conflict,
                "DOMAIN_RULE_VIOLATION",
                "Domain invariant violation.",
                domainException.Message,
                null),

            CohesioApplicationException appException => (
                StatusCodes.Status400BadRequest,
                "APPLICATION_ERROR",
                "Application request could not be processed.",
                appException.Message,
                null),

            BadHttpRequestException => (
                StatusCodes.Status400BadRequest,
                "INVALID_REQUEST",
                "Malformed HTTP request.",
                "The request payload or parameters could not be parsed.",
                null),

            UnauthorizedAccessException => (
                StatusCodes.Status403Forbidden,
                "FORBIDDEN",
                "Access denied.",
                "The caller is not authorized to perform this operation.",
                null),

            _ => (
                StatusCodes.Status500InternalServerError,
                "INTERNAL_ERROR",
                "An unexpected error occurred.",
                "The server encountered an unexpected failure while processing the request.",
                null)
        };
    }
}
