using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Results;
using FluentValidation;
using MediatR;

namespace Cohesio.BuildingBlocks.Application.Behaviors;

/// <summary>
/// Validates a request returning a non-generic <see cref="Result"/> before passing it to the next pipeline step.
/// </summary>
/// <typeparam name="TRequest">The request type being validated.</typeparam>
public sealed class ValidationBehavior<TRequest> : IPipelineBehavior<TRequest, Result>
    where TRequest : IRequest<Result>
{
    private readonly IEnumerable<IValidator<TRequest>> _validators;

    /// <summary>Initializes a new instance of <see cref="ValidationBehavior{TRequest}"/>.</summary>
    public ValidationBehavior(IEnumerable<IValidator<TRequest>> validators)
    {
        _validators = validators;
    }

    /// <summary>Runs all configured validators and short-circuits with validation errors on failure.</summary>
    public async Task<Result> Handle(
        TRequest request,
        RequestHandlerDelegate<Result> next,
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

            return Result.Failure(
                Error.Validation(ErrorValidationCodes.InputInvalidData, message),
                validationErrors);
        }

        return await next(cancellationToken);
    }
}
