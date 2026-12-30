using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Caching;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.IAM.Application.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace Cohesio.IAM.Infrastructure.Authentication;

/// <summary>
/// Production server-side <see cref="IExternalIdentityVerifier"/> implementing:
/// <list type="bullet">
///   <item>Google OIDC ID-token signature, issuer, audience, expiry, and <c>RS256</c> validation via live JWKS discovery.</item>
///   <item>GitHub OAuth 2.0 Authorization Code (+ PKCE) exchange with strict redirect-URI allow-list and <c>/user/emails</c> verification.</item>
///   <item>Single-use, context-bound OAuth CSRF <c>state</c> nonces stored in distributed cache (Redis).</item>
/// </list>
/// </summary>
public sealed class ExternalIdentityVerifier : IExternalIdentityVerifier
{
    /// <summary>Named <see cref="HttpClient"/> used for GitHub OAuth token and API calls.</summary>
    public const string GitHubHttpClientName = "Cohesio.IAM.GitHubOAuth";

    /// <summary>Named <see cref="HttpClient"/> used for Google OIDC discovery and JWKS fetches.</summary>
    public const string GoogleOidcHttpClientName = "Cohesio.IAM.GoogleOidc";

    private readonly IOptions<ExternalAuthOptions> _options;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ICacheService? _cacheService;
    private readonly IClock _clock;
    private readonly ILogger<ExternalIdentityVerifier> _logger;
    private readonly IConfigurationManager<OpenIdConnectConfiguration> _googleConfigManager;

    /// <summary>Initializes <see cref="ExternalIdentityVerifier"/> with optional custom OIDC configuration manager for tests.</summary>
    public ExternalIdentityVerifier(
        IOptions<ExternalAuthOptions> options,
        IHttpClientFactory httpClientFactory,
        IClock clock,
        ILogger<ExternalIdentityVerifier> logger,
        ICacheService? cacheService = null,
        IConfigurationManager<OpenIdConnectConfiguration>? googleConfigurationManager = null)
    {
        _options = options;
        _httpClientFactory = httpClientFactory;
        _clock = clock;
        _logger = logger;
        _cacheService = cacheService;

        if (googleConfigurationManager is not null)
        {
            _googleConfigManager = googleConfigurationManager;
        }
        else
        {
            var metadataAddress = string.IsNullOrWhiteSpace(options.Value.Google.MetadataAddress)
                ? "https://accounts.google.com/.well-known/openid-configuration"
                : options.Value.Google.MetadataAddress;

            var retriever = new HttpDocumentRetriever(httpClientFactory.CreateClient(GoogleOidcHttpClientName))
            {
                RequireHttps = metadataAddress.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            };

            _googleConfigManager = new ConfigurationManager<OpenIdConnectConfiguration>(
                metadataAddress,
                new OpenIdConnectConfigurationRetriever(),
                retriever);
        }
    }

    /// <inheritdoc />
    public async Task<OAuthStateDto> CreateOAuthStateAsync(
        IdentityContext identityContext,
        ExternalAuthProvider provider,
        Guid? contextId,
        CancellationToken cancellationToken = default)
    {
        var rawState = WebEncodersBase64Url(RandomNumberGenerator.GetBytes(32));
        var ttlMinutes = Math.Clamp(_options.Value.OAuthStateLifetimeMinutes, 1, 30);
        var expiresAtUtc = _clock.UtcNow.AddMinutes(ttlMinutes);

        if (_cacheService is not null)
        {
            var stateKey = BuildStateCacheKey(rawState);
            var expectedBinding = BuildStateBinding(identityContext, provider, contextId);
            await _cacheService.SetAsync(
                stateKey,
                expectedBinding,
                new CacheEntryOptions(TimeSpan.FromMinutes(ttlMinutes)),
                cancellationToken);
        }

        return new OAuthStateDto(rawState, expiresAtUtc);
    }

    /// <inheritdoc />
    public async Task<bool> ValidateAndConsumeOAuthStateAsync(
        string state,
        IdentityContext expectedContext,
        ExternalAuthProvider expectedProvider,
        Guid? expectedContextId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(state) || _cacheService is null)
            return false;

        var stateKey = BuildStateCacheKey(state.Trim());
        var storedBinding = await _cacheService.GetAsync<string>(stateKey, cancellationToken);
        if (string.IsNullOrWhiteSpace(storedBinding))
            return false;

        // Strictly single-use: consume immediately regardless of match result
        await _cacheService.RemoveAsync(stateKey, cancellationToken);

        var expectedBinding = BuildStateBinding(expectedContext, expectedProvider, expectedContextId);
        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(storedBinding),
            Encoding.UTF8.GetBytes(expectedBinding));
    }

    /// <inheritdoc />
    public async Task<Result<ExternalIdentityClaimsDto>> VerifyGoogleIdTokenAsync(
        string idToken,
        CancellationToken cancellationToken = default)
    {
        var google = _options.Value.Google;
        if (!google.Enabled || string.IsNullOrWhiteSpace(google.ClientId))
            return Result.Failure<ExternalIdentityClaimsDto>(IamAuthErrors.ExternalProviderDisabled(ExternalAuthProvider.Google));

        if (string.IsNullOrWhiteSpace(idToken))
            return Result.Failure<ExternalIdentityClaimsDto>(IamAuthErrors.ExternalTokenInvalid());

        try
        {
            var oidcConfig = await _googleConfigManager.GetConfigurationAsync(cancellationToken);
            var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };

            var validationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuers = google.ValidIssuers.Length > 0
                    ? google.ValidIssuers
                    : ["https://accounts.google.com", "accounts.google.com"],
                ValidateAudience = true,
                ValidAudiences = [google.ClientId],
                ValidateIssuerSigningKey = true,
                IssuerSigningKeys = oidcConfig.SigningKeys,
                ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
                RequireSignedTokens = true,
                RequireExpirationTime = true,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromSeconds(30)
            };

            var principal = handler.ValidateToken(idToken.Trim(), validationParameters, out _);

            var subject = principal.FindFirst("sub")?.Value;
            var email = principal.FindFirst("email")?.Value;
            var emailVerifiedRaw = principal.FindFirst("email_verified")?.Value;
            var displayName = principal.FindFirst("name")?.Value;

            if (string.IsNullOrWhiteSpace(subject) || string.IsNullOrWhiteSpace(email))
                return Result.Failure<ExternalIdentityClaimsDto>(IamAuthErrors.ExternalTokenInvalid());

            var emailVerified = string.Equals(emailVerifiedRaw, "true", StringComparison.OrdinalIgnoreCase);
            if (!emailVerified)
                return Result.Failure<ExternalIdentityClaimsDto>(IamAuthErrors.ExternalEmailUnverified());

            return Result.Success(new ExternalIdentityClaimsDto(
                ExternalAuthProvider.Google,
                subject.Trim(),
                email.Trim().ToLowerInvariant(),
                EmailVerified: true,
                DisplayName: string.IsNullOrWhiteSpace(displayName) ? null : displayName.Trim()));
        }
        catch (SecurityTokenException ex)
        {
            _logger.LogWarning(ex, "Google ID token validation failed.");
            return Result.Failure<ExternalIdentityClaimsDto>(IamAuthErrors.ExternalTokenInvalid());
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Unexpected failure verifying Google OIDC ID token.");
            return Result.Failure<ExternalIdentityClaimsDto>(IamAuthErrors.ExternalTokenInvalid());
        }
    }

    /// <inheritdoc />
    public async Task<Result<ExternalIdentityClaimsDto>> ExchangeGitHubCodeAsync(
        string authorizationCode,
        string redirectUri,
        string? codeVerifier,
        CancellationToken cancellationToken = default)
    {
        var github = _options.Value.GitHub;
        if (!github.Enabled ||
            string.IsNullOrWhiteSpace(github.ClientId) ||
            string.IsNullOrWhiteSpace(github.ClientSecret))
        {
            return Result.Failure<ExternalIdentityClaimsDto>(IamAuthErrors.ExternalProviderDisabled(ExternalAuthProvider.GitHub));
        }

        if (string.IsNullOrWhiteSpace(authorizationCode) || string.IsNullOrWhiteSpace(redirectUri))
            return Result.Failure<ExternalIdentityClaimsDto>(IamAuthErrors.ExternalTokenInvalid());

        var normalizedRedirect = redirectUri.Trim();
        if (github.AllowedRedirectUris.Length == 0 ||
            !github.AllowedRedirectUris.Contains(normalizedRedirect, StringComparer.Ordinal))
        {
            _logger.LogWarning("Rejected GitHub OAuth code exchange with non-allowlisted redirect URI.");
            return Result.Failure<ExternalIdentityClaimsDto>(IamAuthErrors.ExternalTokenInvalid());
        }

        try
        {
            var client = _httpClientFactory.CreateClient(GitHubHttpClientName);

            // 1. Exchange authorization code (+ optional PKCE code_verifier) for GitHub access token
            var formFields = new Dictionary<string, string>
            {
                ["client_id"] = github.ClientId,
                ["client_secret"] = github.ClientSecret,
                ["code"] = authorizationCode.Trim(),
                ["redirect_uri"] = normalizedRedirect
            };

            if (!string.IsNullOrWhiteSpace(codeVerifier))
                formFields["code_verifier"] = codeVerifier.Trim();

            using var tokenRequest = new HttpRequestMessage(HttpMethod.Post, github.TokenEndpoint)
            {
                Content = new FormUrlEncodedContent(formFields)
            };
            tokenRequest.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            tokenRequest.Headers.UserAgent.ParseAdd("Cohesio-IAM/1.0");

            using var tokenResponse = await client.SendAsync(tokenRequest, cancellationToken);
            if (!tokenResponse.IsSuccessStatusCode)
                return Result.Failure<ExternalIdentityClaimsDto>(IamAuthErrors.ExternalTokenInvalid());

            var tokenJson = await tokenResponse.Content.ReadAsStringAsync(cancellationToken);
            using var tokenDoc = JsonDocument.Parse(tokenJson);
            if (!tokenDoc.RootElement.TryGetProperty("access_token", out var accessTokenProp) ||
                string.IsNullOrWhiteSpace(accessTokenProp.GetString()))
            {
                return Result.Failure<ExternalIdentityClaimsDto>(IamAuthErrors.ExternalTokenInvalid());
            }

            var accessToken = accessTokenProp.GetString()!;

            // 2. Fetch immutable numeric GitHub user ID & display name
            using var userRequest = new HttpRequestMessage(HttpMethod.Get, github.UserEndpoint);
            userRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            userRequest.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
            userRequest.Headers.UserAgent.ParseAdd("Cohesio-IAM/1.0");

            using var userResponse = await client.SendAsync(userRequest, cancellationToken);
            if (!userResponse.IsSuccessStatusCode)
                return Result.Failure<ExternalIdentityClaimsDto>(IamAuthErrors.ExternalTokenInvalid());

            var userJson = await userResponse.Content.ReadAsStringAsync(cancellationToken);
            using var userDoc = JsonDocument.Parse(userJson);
            if (!userDoc.RootElement.TryGetProperty("id", out var idProp))
                return Result.Failure<ExternalIdentityClaimsDto>(IamAuthErrors.ExternalTokenInvalid());

            var providerSubjectId = idProp.ValueKind == JsonValueKind.Number
                ? idProp.GetInt64().ToString(System.Globalization.CultureInfo.InvariantCulture)
                : idProp.GetString();

            if (string.IsNullOrWhiteSpace(providerSubjectId))
                return Result.Failure<ExternalIdentityClaimsDto>(IamAuthErrors.ExternalTokenInvalid());

            string? displayName = null;
            if (userDoc.RootElement.TryGetProperty("name", out var nameProp) && nameProp.ValueKind == JsonValueKind.String)
                displayName = nameProp.GetString();
            if (string.IsNullOrWhiteSpace(displayName) &&
                userDoc.RootElement.TryGetProperty("login", out var loginProp) &&
                loginProp.ValueKind == JsonValueKind.String)
            {
                displayName = loginProp.GetString();
            }

            // 3. Fetch verified primary email from /user/emails
            using var emailsRequest = new HttpRequestMessage(HttpMethod.Get, github.UserEmailsEndpoint);
            emailsRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            emailsRequest.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
            emailsRequest.Headers.UserAgent.ParseAdd("Cohesio-IAM/1.0");

            using var emailsResponse = await client.SendAsync(emailsRequest, cancellationToken);
            if (!emailsResponse.IsSuccessStatusCode)
                return Result.Failure<ExternalIdentityClaimsDto>(IamAuthErrors.ExternalEmailUnverified());

            var emailsJson = await emailsResponse.Content.ReadAsStringAsync(cancellationToken);
            using var emailsDoc = JsonDocument.Parse(emailsJson);
            if (emailsDoc.RootElement.ValueKind != JsonValueKind.Array)
                return Result.Failure<ExternalIdentityClaimsDto>(IamAuthErrors.ExternalEmailUnverified());

            string? verifiedPrimaryEmail = null;
            string? anyVerifiedEmail = null;

            foreach (var item in emailsDoc.RootElement.EnumerateArray())
            {
                var isVerified = item.TryGetProperty("verified", out var vProp) && vProp.ValueKind == JsonValueKind.True;
                if (!isVerified)
                    continue;

                var emailValue = item.TryGetProperty("email", out var eProp) ? eProp.GetString() : null;
                if (string.IsNullOrWhiteSpace(emailValue))
                    continue;

                var isPrimary = item.TryGetProperty("primary", out var pProp) && pProp.ValueKind == JsonValueKind.True;
                if (isPrimary)
                {
                    verifiedPrimaryEmail = emailValue.Trim().ToLowerInvariant();
                    break;
                }

                anyVerifiedEmail ??= emailValue.Trim().ToLowerInvariant();
            }

            var resolvedEmail = verifiedPrimaryEmail ?? anyVerifiedEmail;
            if (string.IsNullOrWhiteSpace(resolvedEmail))
                return Result.Failure<ExternalIdentityClaimsDto>(IamAuthErrors.ExternalEmailUnverified());

            return Result.Success(new ExternalIdentityClaimsDto(
                ExternalAuthProvider.GitHub,
                providerSubjectId,
                resolvedEmail,
                EmailVerified: true,
                DisplayName: string.IsNullOrWhiteSpace(displayName) ? null : displayName.Trim()));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Unexpected failure during GitHub OAuth code exchange.");
            return Result.Failure<ExternalIdentityClaimsDto>(IamAuthErrors.ExternalTokenInvalid());
        }
    }

    private static string BuildStateCacheKey(string rawState)
    {
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawState))).ToLowerInvariant();
        return $"iam:oauth:state:{hash}";
    }

    private static string BuildStateBinding(
        IdentityContext identityContext,
        ExternalAuthProvider provider,
        Guid? contextId) =>
        $"{identityContext}|{provider}|{contextId?.ToString("D") ?? "none"}";

    private static string WebEncodersBase64Url(byte[] bytes) =>
        Convert.ToBase64String(bytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
}
