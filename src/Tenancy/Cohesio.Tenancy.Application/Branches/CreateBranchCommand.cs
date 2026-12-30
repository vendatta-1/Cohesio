using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.Tenancy.Application.Branches;

/// <summary>Command to create a Branch inside an Academy.</summary>
public sealed record CreateBranchCommand(Guid AcademyId, string Name, string? Code = null, string? Location = null) : ICommand<Guid>;
