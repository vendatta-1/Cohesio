using System;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.IAM.Domain.Academy.RoleAssignments;

/// <summary>
/// Strongly typed identifier for an <see cref="AcademyRoleAssignment"/> aggregate within an Academy database.
/// </summary>
/// <remarks>
/// Wraps a non-empty <see cref="Guid"/> so role assignment identifiers cannot be confused with
/// account, membership, role, or branch identifiers.
/// </remarks>
public readonly record struct AcademyRoleAssignmentId : IStronglyTypedId
{
    /// <summary>
    /// Initializes a new <see cref="AcademyRoleAssignmentId"/> from a non-empty <see cref="Guid"/>.
    /// </summary>
    /// <param name="value">The underlying unique identifier value.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="value"/> is <see cref="Guid.Empty"/>.</exception>
    public AcademyRoleAssignmentId(Guid value)
    {
        if (value == Guid.Empty)
            throw new ArgumentException("Academy role assignment ID cannot be empty.", nameof(value));

        Value = value;
    }

    /// <summary>Gets the underlying GUID value.</summary>
    public Guid Value { get; }

    /// <summary>Gets whether the identifier is uninitialized.</summary>
    public bool IsEmpty => Value == Guid.Empty;

    /// <summary>Creates a new unique <see cref="AcademyRoleAssignmentId"/>.</summary>
    public static AcademyRoleAssignmentId New() => new(Guid.NewGuid());
}
