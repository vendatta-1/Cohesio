using System;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.IAM.Domain.Academy.Delegations;

/// <summary>
/// Strongly typed identifier for an <see cref="AcademyAuthorizationDelegation"/> aggregate.
/// </summary>
public readonly record struct AcademyAuthorizationDelegationId : IStronglyTypedId
{
    /// <summary>
    /// Initializes a new <see cref="AcademyAuthorizationDelegationId"/> from a non-empty <see cref="Guid"/>.
    /// </summary>
    /// <param name="value">The underlying unique identifier value.</param>
    public AcademyAuthorizationDelegationId(Guid value)
    {
        if (value == Guid.Empty)
            throw new ArgumentException("Academy authorization delegation ID cannot be empty.", nameof(value));

        Value = value;
    }

    /// <summary>Gets the underlying GUID value.</summary>
    public Guid Value { get; }

    /// <summary>Gets whether the identifier is uninitialized.</summary>
    public bool IsEmpty => Value == Guid.Empty;

    /// <summary>Creates a new unique <see cref="AcademyAuthorizationDelegationId"/>.</summary>
    public static AcademyAuthorizationDelegationId New() => new(Guid.NewGuid());
}
