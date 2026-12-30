using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>Handles <see cref="ResendAcademyEmailVerificationCommand"/> with anti-enumeration semantics.</summary>
public sealed class ResendAcademyEmailVerificationCommandHandler(
    IAcademyAuthenticationService authenticationService) : ICommandHandler<ResendAcademyEmailVerificationCommand>
{
    /// <summary>Queues a fresh email confirmation token if an unconfirmed Academy Account exists for the supplied email.</summary>
    public Task<Result> Handle(ResendAcademyEmailVerificationCommand request, CancellationToken cancellationToken) =>
        authenticationService.ResendEmailVerificationAsync(request.AcademyId, request.Email, cancellationToken);
}
