using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Results;
using FluentValidation;
using MediatR;

namespace Cohesio.BuildingBlocks.Application.Behaviors;

/// <summary>
/// Validates a request returning <see cref="Result{TValue}"/> before passing it to the next pipeline step.
/// </summary>
/// <typeparam name="TRequest">The request type being validated.</typeparam>
/// <typeparam name="TResponse">The type of value returned by the request.</typeparam>
public class ValidationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, Result<TResponse>>
    where TRequest : IRequest<Result<TResponse>>
{
    private readonly IEnumerable<IValidator<TRequest>> _validators;

    /// <summary>Initializes a new instance of <see cref="ValidationBehavior{TRequest, TResponse}"/>.</summary>
    public ValidationBehavior(IEnumerable<IValidator<TRequest>> validators)
    {
        _validators = validators;
    }

    /// <summary>Runs all configured validators and short-circuits with validation errors on failure.</summary>
    public async Task<Result<TResponse>> Handle(
        TRequest request,
        RequestHandlerDelegate<Result<TResponse>> next,
        CancellationToken cancellationToken)
    {
        var validators = _validators as IValidator<TRequest>[] ?? _validators.ToArray();
        if (validators.Length == 0)
            return await next(cancellationToken);

        var results = await Task.WhenAll(
            validators.Select(v =>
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
