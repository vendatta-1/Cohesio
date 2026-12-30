using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Email;
using Cohesio.BuildingBlocks.Application.Abstractions.Outbox;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Infrastructure.Outbox;
using Cohesio.IAM.Application.Authentication;
using Cohesio.IAM.Infrastructure.Authentication;
using Cohesio.IAM.Infrastructure.Platform.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace Cohesio.IAM.Infrastructure.Tests.Authentication;

/// <summary>
/// Verifies Pass 2 server-side Google OIDC JWKS validation, GitHub OAuth 2.0 Authorization Code + PKCE exchange,
/// single-use OAuth CSRF state protection, and the Outbox-backed IAM transactional email pipeline.
/// </summary>
public sealed class ExternalIdentityVerifierAndOutboxEmailTests
{
    private sealed class StubHttpClientFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }

    private sealed class StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(responder(request));
    }

    private sealed class CapturingEmailSender : IEmailSender
    {
        public List<EmailMessage> Sent { get; } = [];

        public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
        {
            Sent.Add(message);
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task Google_OIDC_JWKS_verification_validates_RS256_signature_and_email_verified_claim()
    {
        using var rsa = RSA.Create(2048);
        var signingKey = new RsaSecurityKey(rsa) { KeyId = "google-test-kid-1" };

        var oidcConfig = new OpenIdConnectConfiguration
        {
            Issuer = "https://accounts.google.com"
        };
        oidcConfig.SigningKeys.Add(signingKey);

        var configManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(oidcConfig);
        var options = Options.Create(new ExternalAuthOptions
        {
            Google = new GoogleExternalAuthOptions
            {
                Enabled = true,
                ClientId = "cohesio-google-client-id.apps.googleusercontent.com"
            }
        });

        var verifier = new ExternalIdentityVerifier(
            options,
            new StubHttpClientFactory(new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK))),
            new MutableTestClock(DateTimeOffset.UtcNow),
            NullLogger<ExternalIdentityVerifier>.Instance,
            new InMemoryTestCacheService(),
            configManager);

        // 1. Valid RS256 signed Google ID token
        var validToken = CreateSignedGoogleJwt(signingKey, "google-sub-999", "Alice@Example.com", emailVerified: true);
        var validResult = await verifier.VerifyGoogleIdTokenAsync(validToken);
        Assert.True(validResult.IsSuccess);
        Assert.Equal(ExternalAuthProvider.Google, validResult.Value.Provider);
        Assert.Equal("google-sub-999", validResult.Value.ProviderSubjectId);
        Assert.Equal("alice@example.com", validResult.Value.Email);
        Assert.True(validResult.Value.EmailVerified);

        // 2. Unverified email rejected
        var unverifiedToken = CreateSignedGoogleJwt(signingKey, "google-sub-999", "alice@example.com", emailVerified: false);
        var unverifiedResult = await verifier.VerifyGoogleIdTokenAsync(unverifiedToken);
        Assert.True(unverifiedResult.IsFailure);
        Assert.Equal(IamAuthErrorCodes.ExternalEmailUnverified.Value, unverifiedResult.Error.Code);

        // 3. Token signed by a DIFFERENT RSA key rejected
        using var attackerRsa = RSA.Create(2048);
        var forgedToken = CreateSignedGoogleJwt(new RsaSecurityKey(attackerRsa), "google-sub-999", "alice@example.com", emailVerified: true);
        var forgedResult = await verifier.VerifyGoogleIdTokenAsync(forgedToken);
        Assert.True(forgedResult.IsFailure);
        Assert.Equal(IamAuthErrorCodes.ExternalTokenInvalid.Value, forgedResult.Error.Code);
    }

    [Fact]
    public async Task GitHub_OAuth_code_exchange_enforces_redirect_allowlist_and_fetches_verified_primary_email()
    {
        var handler = new StubHttpMessageHandler(req =>
        {
            var url = req.RequestUri!.ToString();
            if (url == "https://github.com/login/oauth/access_token")
            {
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("{\"access_token\":\"gho_test_token\"}", Encoding.UTF8, "application/json")
                };
            }

            if (url == "https://api.github.com/user")
            {
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("{\"id\":424242,\"name\":\"Dev GitHub\",\"login\":\"devgh\"}", Encoding.UTF8, "application/json")
                };
            }

            if (url == "https://api.github.com/user/emails")
            {
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(
                        "[{\"email\":\"secondary@gh.io\",\"primary\":false,\"verified\":true},{\"email\":\"Primary@GH.io\",\"primary\":true,\"verified\":true}]",
                        Encoding.UTF8,
                        "application/json")
                };
            }

            return new HttpResponseMessage(HttpStatusCode.NotFound);
        });

        var cache = new InMemoryTestCacheService();
        var options = Options.Create(new ExternalAuthOptions
        {
            GitHub = new GitHubExternalAuthOptions
            {
                Enabled = true,
                ClientId = "gh-client-id",
                ClientSecret = "gh-client-secret",
                AllowedRedirectUris = ["https://app.cohesio.io/auth/callback/github"]
            }
        });

        var verifier = new ExternalIdentityVerifier(
            options,
            new StubHttpClientFactory(handler),
            new MutableTestClock(DateTimeOffset.UtcNow),
            NullLogger<ExternalIdentityVerifier>.Instance,
            cache);

        // 1. Disallowed redirect URI rejected
        var badRedirect = await verifier.ExchangeGitHubCodeAsync("code-123", "https://evil.example/cb", "pkce-verifier");
        Assert.True(badRedirect.IsFailure);
        Assert.Equal(IamAuthErrorCodes.ExternalTokenInvalid.Value, badRedirect.Error.Code);

        // 2. Allowlisted redirect URI succeeds
        var ok = await verifier.ExchangeGitHubCodeAsync("code-123", "https://app.cohesio.io/auth/callback/github", "pkce-verifier");
        Assert.True(ok.IsSuccess);
        Assert.Equal(ExternalAuthProvider.GitHub, ok.Value.Provider);
        Assert.Equal("424242", ok.Value.ProviderSubjectId);
        Assert.Equal("primary@gh.io", ok.Value.Email);
        Assert.True(ok.Value.EmailVerified);

        // 3. OAuth CSRF state is single-use and context-bound
        var academyId = Guid.NewGuid();
        var state = await verifier.CreateOAuthStateAsync(IdentityContext.Academy, ExternalAuthProvider.GitHub, academyId);
        Assert.False(await verifier.ValidateAndConsumeOAuthStateAsync(state.State, IdentityContext.Tenant, ExternalAuthProvider.GitHub, null));

        var state2 = await verifier.CreateOAuthStateAsync(IdentityContext.Academy, ExternalAuthProvider.GitHub, academyId);
        Assert.True(await verifier.ValidateAndConsumeOAuthStateAsync(state2.State, IdentityContext.Academy, ExternalAuthProvider.GitHub, academyId));
        Assert.False(await verifier.ValidateAndConsumeOAuthStateAsync(state2.State, IdentityContext.Academy, ExternalAuthProvider.GitHub, academyId));
    }

    [Fact]
    public async Task OutboxAuthNotificationDispatcher_persists_and_delivers_rendered_transactional_email()
    {
        var clock = new MutableTestClock(new DateTimeOffset(2026, 12, 30, 12, 0, 0, TimeSpan.Zero));
        var emailSender = new CapturingEmailSender();
        var dbName = $"platform-outbox-email-{Guid.NewGuid():N}";

        var services = new ServiceCollection();
        services.AddDbContext<PlatformIamDbContext>(o => o.UseInMemoryDatabase(dbName));
        services.AddSingleton<Cohesio.BuildingBlocks.Application.Abstractions.Time.IClock>(clock);
        services.AddSingleton<IEmailSender>(emailSender);
        services.Configure<AuthEmailOptions>(o => o.FrontendBaseUrl = "https://app.cohesio.io");
        services.Configure<OutboxDispatchOptions>(_ => { });
        services.AddScoped<AuthEmailTemplateRenderer>();
        services.AddScoped<IOutboxMessageProcessor, AuthNotificationOutboxProcessor>();
        services.AddScoped<IAuthNotificationDispatcher, OutboxAuthNotificationDispatcher>();
        services.AddScoped<OutboxProcessorService<PlatformIamDbContext>>();
        services.AddLogging();

        await using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var dispatcher = scope.ServiceProvider.GetRequiredService<IAuthNotificationDispatcher>();
        var db = scope.ServiceProvider.GetRequiredService<PlatformIamDbContext>();
        var processor = scope.ServiceProvider.GetRequiredService<OutboxProcessorService<PlatformIamDbContext>>();

        await dispatcher.DispatchAsync(new AuthNotificationMessage(
            IdentityContext.Platform,
            AuthNotificationType.PasswordReset,
            "ops@cohesio.io",
            Token: "reset-token-xyz",
            ExpiresAtUtc: clock.UtcNow.AddMinutes(15),
            ContextId: null));

        Assert.Equal(1, await db.OutboxMessages.CountAsync());
        var processed = await processor.ProcessBatchAsync();
        Assert.Equal(1, processed);

        var sentEmail = Assert.Single(emailSender.Sent);
        Assert.Equal("ops@cohesio.io", sentEmail.To);
        Assert.Contains("Password reset", sentEmail.Subject);
        Assert.Contains("reset-token-xyz", sentEmail.HtmlBody);
        Assert.Contains("reset-token-xyz", sentEmail.PlainTextBody);

        var storedOutbox = await db.OutboxMessages.SingleAsync();
        Assert.Equal(OutboxMessageStatus.Dispatched, storedOutbox.Status);
    }

    private static string CreateSignedGoogleJwt(
        RsaSecurityKey signingKey,
        string sub,
        string email,
        bool emailVerified)
    {
        var now = DateTime.UtcNow;
        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = "https://accounts.google.com",
            Audience = "cohesio-google-client-id.apps.googleusercontent.com",
            Subject = new ClaimsIdentity(
            [
                new Claim("sub", sub),
                new Claim("email", email),
                new Claim("email_verified", emailVerified ? "true" : "false"),
                new Claim("name", "Alice Example")
            ]),
            NotBefore = now.AddMinutes(-1),
            Expires = now.AddMinutes(10),
            SigningCredentials = new SigningCredentials(signingKey, SecurityAlgorithms.RsaSha256)
        };

        var handler = new JwtSecurityTokenHandler();
        return handler.WriteToken(handler.CreateToken(descriptor));
    }
}
