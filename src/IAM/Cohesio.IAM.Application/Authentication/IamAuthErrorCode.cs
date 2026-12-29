using System;
using Cohesio.BuildingBlocks.Application.Results;

namespace Cohesio.IAM.Application.Authentication;

/// <summary>
/// Strongly typed <see cref="IErrorCode"/> value object representing a machine-readable IAM authentication error code.
/// </summary>
public sealed record IamAuthErrorCode : IErrorCode
{
    /// <summary>Creates a validated <see cref="IamAuthErrorCode"/>.</summary>
    public IamAuthErrorCode(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        Value = value.Trim();
    }

    /// <inheritdoc />
    public string Value { get; }
}
