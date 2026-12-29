using System;
using System.Text.RegularExpressions;
using Cohesio.BuildingBlocks.Domain.Exceptions;

namespace Cohesio.IAM.Domain.Tenant.Permissions;

public sealed partial record TenantPermissionCode
{
    [GeneratedRegex(@"^tenant\.[a-z0-9-]+(\.[a-z0-9-]+)+$", RegexOptions.Compiled)]
    private static partial Regex CodePattern();

    public string Value { get; }

    public TenantPermissionCode(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);

        var normalized = value.Trim().ToLowerInvariant();
        if (normalized.Length > 150 || !CodePattern().IsMatch(normalized))
        {
            throw new DomainRuleViolationException(
                $"Tenant permission code '{value}' must match 'tenant.{{resource}}.{{action}}'.");
        }

        Value = normalized;
    }

    public override string ToString() => Value;
}
