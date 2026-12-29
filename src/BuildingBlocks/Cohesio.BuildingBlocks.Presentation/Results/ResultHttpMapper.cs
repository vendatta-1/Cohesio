using System;
using System.Collections.Generic;
using System.Linq;
using Cohesio.BuildingBlocks.Application.Results;
using Microsoft.AspNetCore.Http;

namespace Cohesio.BuildingBlocks.Presentation.Results;

/// <summary>
/// Centralizes mapping of Application <see cref="Result"/> and <see cref="Result{TValue}"/> outcomes
/// into consistent ASP.NET Core HTTP responses and RFC 7807 ProblemDetails payloads.
/// </summary>
public static class ResultHttpMapper
{
    /// <summary>Maps a non-generic <see cref="Result"/> to 204 No Content on success or ProblemDetails on failure.</summary>
    public static IResult ToNoContentOrProblem(this Result result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return result.IsSuccess ? Microsoft.AspNetCore.Http.Results.NoContent() : ToProblem(result);
    }

    /// <summary>Maps a non-generic <see cref="Result"/> to 202 Accepted on success or ProblemDetails on failure.</summary>
    public static IResult ToAcceptedOrProblem(this Result result, string? uri = null)
    {
        ArgumentNullException.ThrowIfNull(result);
        return result.IsSuccess ? Microsoft.AspNetCore.Http.Results.Accepted(uri) : ToProblem(result);
    }

    /// <summary>Maps a <see cref="Result{TValue}"/> to 200 OK on success or ProblemDetails on failure.</summary>
    public static IResult ToOkOrProblem<TValue>(this Result<TValue> result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return result.IsSuccess ? Microsoft.AspNetCore.Http.Results.Ok(result.Value) : ToProblem(result);
    }

    /// <summary>Maps a <see cref="Result{TValue}"/> to 202 Accepted on success or ProblemDetails on failure.</summary>
    public static IResult ToAcceptedOrProblem<TValue>(this Result<TValue> result, string? uri = null)
    {
        ArgumentNullException.ThrowIfNull(result);
        return result.IsSuccess ? Microsoft.AspNetCore.Http.Results.Accepted(uri, result.Value) : ToProblem(result);
    }

    /// <summary>Maps a creation <see cref="Result{TValue}"/> to 201 Created with a Location URI on success or ProblemDetails on failure.</summary>
    public static IResult ToCreatedOrProblem<TValue>(this Result<TValue> result, Func<TValue, string> locationFactory)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(locationFactory);

        if (result.IsFailure)
            return ToProblem(result);

        var location = locationFactory(result.Value);
        return Microsoft.AspNetCore.Http.Results.Created(location, new { id = result.Value });
    }

    /// <summary>Converts a failed <see cref="Result"/> into an RFC 7807 ProblemDetails HTTP response matching its <see cref="ErrorType"/>.</summary>
    public static IResult ToProblem(this Result result)
    {
        ArgumentNullException.ThrowIfNull(result);

        if (result.IsSuccess)
            throw new InvalidOperationException("Cannot map a successful result to an HTTP problem response.");

        var (statusCode, title) = result.Error.ErrorType switch
        {
            ErrorType.Validation => (StatusCodes.Status400BadRequest, "Validation Failed"),
            ErrorType.Unauthorized => (StatusCodes.Status401Unauthorized, "Unauthorized"),
            ErrorType.Forbidden => (StatusCodes.Status403Forbidden, "Forbidden"),
            ErrorType.NotFound => (StatusCodes.Status404NotFound, "Not Found"),
            ErrorType.Conflict => (StatusCodes.Status409Conflict, "Conflict"),
            _ => (StatusCodes.Status500InternalServerError, "Application Failure")
        };

        var extensions = new Dictionary<string, object?>
        {
            ["code"] = result.Error.Code,
            ["errorCode"] = result.Error.Code
        };

        if (result.ValidationErrors.Count > 0)
        {
            extensions["errors"] = result.ValidationErrors
                .Select(e => new
                {
                    code = e.Code.Value,
                    property = e.PropertyName,
                    message = e.Message
                })
                .ToArray();
        }

        return Microsoft.AspNetCore.Http.Results.Problem(
            title: title,
            detail: result.Error.Message,
            statusCode: statusCode,
            extensions: extensions);
    }
}
