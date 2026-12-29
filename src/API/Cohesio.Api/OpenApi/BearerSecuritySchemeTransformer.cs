using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Cohesio.Api.OpenApi;

/// <summary>
/// OpenAPI document transformer that attaches an HTTP Bearer JWT security scheme so Scalar UI
/// provides an interactive bearer-token authorization panel for Platform, Tenant, and Academy endpoints.
/// </summary>
public sealed class BearerSecuritySchemeTransformer : IOpenApiDocumentTransformer
{
    /// <inheritdoc />
    public Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken)
    {
        document.Info.Title = "Cohesio API";
        document.Info.Version = "v1";
        document.Info.Description =
            "Cohesio Modular Monolith SaaS LMS API — Platform IAM, Tenant Administration IAM, and Academy IAM.";

        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "Paste a Platform, Tenant, or Academy JWT access token obtained from the corresponding sign-in endpoint."
        };

        return Task.CompletedTask;
    }
}
