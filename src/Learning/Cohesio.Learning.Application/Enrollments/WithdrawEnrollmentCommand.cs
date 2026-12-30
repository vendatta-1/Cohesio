using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.Learning.Application.Enrollments;

/// <summary>Withdraws an enrollment (allowed by the owning learner or authorized Academy staff).</summary>
public sealed record WithdrawEnrollmentCommand(Guid AcademyId, Guid EnrollmentId) : ICommand;
