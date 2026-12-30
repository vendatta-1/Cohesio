using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.People.Application.Associations;

/// <summary>Establishes a 1:1 association between an Academy <see cref="Domain.Person"/> and an IAM <c>AcademyAccountId</c>.</summary>
public sealed record LinkPersonToAccountCommand(
    Guid AcademyId,
    Guid PersonId,
    Guid AcademyAccountId) : ICommand<Guid>;
