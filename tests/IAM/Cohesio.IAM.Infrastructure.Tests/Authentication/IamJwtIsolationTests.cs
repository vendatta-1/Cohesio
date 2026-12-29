using System;
using System.IdentityModel.Tokens.Jwt;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Infrastructure.Actors;
using Cohesio.IAM.Application.Authentication;
using Cohesio.IAM.Infrastructure.Authentication;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace Cohesio.IAM.Infrastructure.Tests.Authentication;

/// <summary>
/// Verifies strict cryptographic and claim-level isolation across Platform, Tenant, and Academy JWT tokens.
/// </summary>
public sealed class IamJwtIsolationTests
{
    private static JwtTokenService CreateService(DateTimeOffset? now = null)
    {
        var jwtOptions = new IamJwtOptions();
        jwtOptions.Platform.SigningKey = "platform-only-super-secret-signing-key-32bytes!!";
        jwtOptions.Tenant.SigningKey = "tenant-only-super-secret-signing-key-32bytes!!!!";
        jwtOptions.Academy.SigningKey = "academy-only-super-secret-signing-key-32bytes!!!";

        return new JwtTokenService(
            Options.Create(jwtOptions),
            new MutableTestClock(now ?? DateTimeOffset.UtcNow));
    }

    [Fact]
    public void Issued_tokens_validate_only_within_their_own_identity_context()
    {
        var service = CreateService();
        var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };

        var (platformToken, _) = service.IssueAccessToken(
            IdentityContext.Platform,
            ActorType.Human,
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            AuthAssuranceLevel.Aal2);

        var tenantId = Guid.NewGuid();
        var (tenantToken, _) = service.IssueAccessToken(
            IdentityContext.Tenant,
            ActorType.Human,
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            AuthAssuranceLevel.Aal1,
            contextId: tenantId);

        var academyId = Guid.NewGuid();
        var (academyToken, _) = service.IssueAccessToken(
            IdentityContext.Academy,
            ActorType.Human,
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            AuthAssuranceLevel.Aal1,
            contextId: academyId);

        // Each token validates against its own context parameters
        var platformPrincipal = handler.ValidateToken(platformToken, service.BuildValidationParameters(IdentityContext.Platform), out _);
        Assert.Equal(IdentityContext.Platform.ToString(), platformPrincipal.FindFirst(ActorClaimTypes.IdentityContext)?.Value);
        Assert.Null(platformPrincipal.FindFirst(ActorClaimTypes.ContextId));

        var tenantPrincipal = handler.ValidateToken(tenantToken, service.BuildValidationParameters(IdentityContext.Tenant), out _);
        Assert.Equal(IdentityContext.Tenant.ToString(), tenantPrincipal.FindFirst(ActorClaimTypes.IdentityContext)?.Value);
        Assert.Equal(tenantId.ToString("D"), tenantPrincipal.FindFirst(ActorClaimTypes.ContextId)?.Value);

        var academyPrincipal = handler.ValidateToken(academyToken, service.BuildValidationParameters(IdentityContext.Academy), out _);
        Assert.Equal(IdentityContext.Academy.ToString(), academyPrincipal.FindFirst(ActorClaimTypes.IdentityContext)?.Value);
        Assert.Equal(academyId.ToString("D"), academyPrincipal.FindFirst(ActorClaimTypes.ContextId)?.Value);

        // Cross-context validation MUST fail
        Assert.ThrowsAny<SecurityTokenException>(() =>
            handler.ValidateToken(platformToken, service.BuildValidationParameters(IdentityContext.Tenant), out _));
        Assert.ThrowsAny<SecurityTokenException>(() =>
            handler.ValidateToken(tenantToken, service.BuildValidationParameters(IdentityContext.Academy), out _));
        Assert.ThrowsAny<SecurityTokenException>(() =>
            handler.ValidateToken(academyToken, service.BuildValidationParameters(IdentityContext.Platform), out _));
    }
}
