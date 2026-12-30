using System;
using Cohesio.Tenancy.Domain;

namespace Cohesio.Tenancy.Application.Branches;

/// <summary>Read model representing an Academy <see cref="Branch"/>.</summary>
public sealed record BranchDto(Guid Id, Guid AcademyId, string Name, string? Code, string? Location, BranchStatus Status)
{
    public static BranchDto FromEntity(Branch b) => new(b.Id, b.AcademyId, b.Name, b.Code, b.Location, b.Status);
}
