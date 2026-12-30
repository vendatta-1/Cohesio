using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.Learning.Application.Abstractions;
using Cohesio.Learning.Application.Errors;

namespace Cohesio.Learning.Application.Enrollments;

/// <summary>Handles <see cref="WithdrawEnrollmentCommand"/>.</summary>
public sealed class WithdrawEnrollmentCommandHandler(
    ILearningRepository learningRepository,
    ILearningUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock)
    : ICommandHandler<WithdrawEnrollmentCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(WithdrawEnrollmentCommand request, CancellationToken cancellationToken)
    {
        var actor = currentActor.Actor;
        if (actor is null)
            return Result.Failure(LearningErrors.ActorRequired());

        var enrollment = await learningRepository.GetEnrollmentByIdAsync(request.AcademyId, request.EnrollmentId, cancellationToken);
        if (enrollment is null)
            return Result.Failure(LearningErrors.EnrollmentNotFound(request.EnrollmentId));

        if (enrollment.AcademyAccountId != actor.ActorId)
            return Result.Failure(LearningErrors.EnrollmentAccessDenied());

        enrollment.Withdraw(clock.UtcNow, actor);
        return await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
