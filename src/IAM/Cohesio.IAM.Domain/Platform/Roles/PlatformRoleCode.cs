using System;
using System.Text.RegularExpressions;
using Cohesio.BuildingBlocks.Domain.Exceptions;

namespace Cohesio.IAM.Domain.Platform.Roles;

public sealed partial record PlatformRoleCode
{
    [GeneratedRegex(@"^[a-z][a-z0-9_-]{1,99}$", RegexOptions.Compiled)]
    private static partial Regex CodePattern();

    public string Value { get; }

    public PlatformRoleCode(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);

        var normalized = value.Trim().ToLowerInvariant();
        if (!CodePattern().IsMatch(normalized))
        {
            throw new DomainRuleViolationException(
                $"Platform role code '{value}' must start with a lowercase letter and contain only lowercase letters, digits, hyphens, or underscores (2-100 chars).");
        }

        Value = normalized;
    }

    public override string ToString() => Value;
}
