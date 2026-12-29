using System;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Cohesio.BuildingBlocks.Application.Abstractions.Idempotency;

/// <summary>
/// Computes deterministic uppercase SHA-256 request hashes for <see cref="IdempotencyRequest"/> payloads.
/// </summary>
public static class IdempotencyRequestHasher
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    /// <summary>Computes the uppercase hexadecimal SHA-256 digest of a raw UTF-8 payload string.</summary>
    public static string ComputeSha256(string payload)
    {
        ArgumentNullException.ThrowIfNull(payload);
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(payload));
        return Convert.ToHexString(bytes);
    }

    /// <summary>Serializes <paramref name="payload"/> using canonical web JSON options and computes its SHA-256 hash.</summary>
    public static string ComputeSha256<TPayload>(TPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);
        var json = JsonSerializer.Serialize(payload, SerializerOptions);
        return ComputeSha256(json);
    }
}
