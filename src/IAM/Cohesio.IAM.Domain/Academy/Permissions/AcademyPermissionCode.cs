using System;
using System.Text.RegularExpressions;
using Cohesio.BuildingBlocks.Domain.Exceptions;

namespace Cohesio.IAM.Domain.Academy.Permissions;

public sealed partial record AcademyPermissionCode
{
    [GeneratedRegex(@"^[a-z][a-z0-9-]*(\.[a-z0-9-]+)+$", RegexOptions.Compiled)]
    private static partial Regex CodePattern();

    public string Value { get; }

    public AcademyPermissionCode(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);

        var normalized = value.Trim().ToLowerInvariant();
        if (normalized.Length > 150 ||
            !CodePattern().IsMatch(normalized) ||
            normalized.StartsWith("platform.", StringComparison.Ordinal) ||
            normalized.StartsWith("tenant.", StringComparison.Ordinal))
        {
            throw new DomainRuleViolationException(
                $"Academy permission code '{value}' must be a valid lowercase '<resource>.<action>' code and must not belong to Platform or Tenant namespaces.");
        }

        Value = normalized;
    }

    public override string ToString() => Value;
}
