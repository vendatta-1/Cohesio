
using Cohesio.BuildingBlocks.Application.Results;
using FluentValidation;
using MediatR;

namespace Cohesio.BuildingBlocks.Application.Behaviors;

/// <summary>
/// Validates a request before passing it to the next pipeline step.
/// </summary>
/// <typeparam name="TRequest">The request type being validated.</typeparam>
/// <typeparam name="TResponse">The type of value returned by the request.</typeparam>
public class ValidationBehavior<TRequest,TResponse> :IPipelineBehavior<TRequest, Result<TResponse>>
where TRequest : IRequest<Result<TResponse>>
{
    private readonly IEnumerable<IValidator<TRequest>> _validators;

    /// <summary>
    /// Initializes a new instance of the <see cref="ValidationBehavior{TRequest, TResponse}"/> class.
    /// </summary>
    /// <param name="validators">The validators to apply to requests of this type.</param>
    public ValidationBehavior(IEnumerable<IValidator<TRequest>> validators)
    {
        _validators = validators;
    }
    /// <summary>
    /// Runs all configured validators and continues the pipeline only when validation succeeds.
    /// </summary>
    /// <param name="request">The request to validate.</param>
    /// <param name="next">The next pipeline step.</param>
    /// <param name="cancellationToken">A token that can cancel validation or request handling.</param>
    /// <returns>A validation failure result, or the result produced by the next pipeline step.</returns>
    public async Task<Result<TResponse>> Handle(TRequest request, RequestHandlerDelegate<Result<TResponse>> next, CancellationToken cancellationToken)
    {

        var results = await Task.WhenAll(
            _validators.Select(v =>
                v.ValidateAsync(
                    new ValidationContext<TRequest>(request),
                    cancellationToken)));
        var failures = results.SelectMany(e => e.Errors).ToList();
        if (failures.Count > 0)
        {
            var validationErrors = failures
                .Select(failure => new ValidationError(
                    ErrorValidationCodes.InputInvalidData,
                    failure.ErrorMessage,
                    failure.PropertyName))
                .ToArray();
            var message = string.Join(
                "; ",
                validationErrors.Select(validationError =>
                    validationError.PropertyName is null
                        ? validationError.Message
                        : $"{validationError.PropertyName}: {validationError.Message}"));

            return Result.Failure<TResponse>(
                Error.Validation(ErrorValidationCodes.InputInvalidData, message),
                validationErrors);

        }

        return await next(cancellationToken);
    }
}

/// <summary>
/// Represents an error code used for request validation failures.
/// </summary>
/// <param name="Value">The string value of the validation error code.</param>
public sealed record ErrorValidationCode(string Value) : IErrorCode
{

}

/// <summary>
/// Provides error codes used by application request validation.
/// </summary>
public static class ErrorValidationCodes
{
    /// <summary>
    /// Gets the error code used when request data is invalid.
    /// </summary>
    public static readonly ErrorValidationCode InputInvalidData = new ErrorValidationCode("Input.InvalidData");
}