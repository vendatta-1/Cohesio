using System;
using System.Text.RegularExpressions;
using Cohesio.BuildingBlocks.Domain.Exceptions;

namespace Cohesio.IAM.Domain.Platform.Permissions;

public sealed partial record PlatformPermissionCode
{
    [GeneratedRegex(@"^platform\.[a-z0-9-]+(\.[a-z0-9-]+)+$", RegexOptions.Compiled)]
    private static partial Regex CodePattern();

    public string Value { get; }

    public PlatformPermissionCode(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);

        var normalized = value.Trim().ToLowerInvariant();
        if (normalized.Length > 150 || !CodePattern().IsMatch(normalized))
        {
            throw new DomainRuleViolationException(
                $"Platform permission code '{value}' must match 'platform.{{resource}}.{{action}}'.");
        }

        Value = normalized;
    }

    public override string ToString() => Value;
}
