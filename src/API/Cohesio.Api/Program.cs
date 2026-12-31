using System;
using System.Linq;
using System.Text.Json;
using Cohesio.Api.Development;
using Cohesio.Api.Health;
using Cohesio.Api.OpenApi;
using Cohesio.Api.Providers;
using Cohesio.Billing.Application;
using Cohesio.Billing.Infrastructure;
using Cohesio.Billing.Presentation;
using Cohesio.BuildingBlocks.Application;
using Cohesio.BuildingBlocks.Application.Abstractions.Modules;
using Cohesio.BuildingBlocks.Application.Abstractions.Outbox;
using Cohesio.BuildingBlocks.Application.Abstractions.Tenancy;
using Cohesio.BuildingBlocks.Application.Behaviors;
using Cohesio.BuildingBlocks.Infrastructure;
using Cohesio.BuildingBlocks.Infrastructure.Caching;
using Cohesio.BuildingBlocks.Infrastructure.Email;
using Cohesio.BuildingBlocks.Presentation;
using Cohesio.Catalog.Application;
using Cohesio.Catalog.Infrastructure;
using Cohesio.Catalog.Presentation;
using Cohesio.IAM.Application;
using Cohesio.IAM.Application.Authentication;
using Cohesio.IAM.Infrastructure;
using Cohesio.IAM.Infrastructure.Academy.Persistence;
using Cohesio.IAM.Infrastructure.Authentication;
using Cohesio.IAM.Presentation;
using Cohesio.Learning.Application;
using Cohesio.Learning.Infrastructure;
using Cohesio.Learning.Presentation;
using Cohesio.Offerings.Application;
using Cohesio.Offerings.Infrastructure;
using Cohesio.Offerings.Presentation;
using Cohesio.People.Application;
using Cohesio.People.Infrastructure;
using Cohesio.People.Presentation;
using Cohesio.Tenancy.Application;
using Cohesio.Tenancy.Infrastructure;
using Cohesio.Tenancy.Presentation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Scalar.AspNetCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, services, loggerConfiguration) =>
{
    loggerConfiguration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext();
});

var controlPlaneConnectionString = builder.Configuration.GetConnectionString("ControlPlane")
    ?? throw new InvalidOperationException("Connection string 'ConnectionStrings:ControlPlane' is required.");

var academyDefaultConnectionString = builder.Configuration.GetConnectionString("AcademyDefault")
    ?? throw new InvalidOperationException("Connection string 'ConnectionStrings:AcademyDefault' is required.");

var redisConnectionString = builder.Configuration.GetConnectionString("Redis")
    ?? throw new InvalidOperationException("Connection string 'ConnectionStrings:Redis' is required.");

var redisInstanceName = builder.Configuration["Cohesio:Redis:InstanceName"] ?? "Cohesio:";

// 1. BuildingBlocks Application (MediatR pipeline behaviors + validators across all 7 standalone modules),
//    Infrastructure, distributed Redis cache, SMTP email, and shared HTTP presentation
builder.Services.AddBuildingBlocksApplication(
    options => builder.Configuration.GetSection($"Cohesio:{PerformanceOptions.SectionName}").Bind(options),
    typeof(Cohesio.IAM.Application.DependencyInjection).Assembly,
    typeof(Cohesio.Tenancy.Application.DependencyInjection).Assembly,
    typeof(Cohesio.Billing.Application.DependencyInjection).Assembly,
    typeof(Cohesio.People.Application.DependencyInjection).Assembly,
    typeof(Cohesio.Catalog.Application.DependencyInjection).Assembly,
    typeof(Cohesio.Offerings.Application.DependencyInjection).Assembly,
    typeof(Cohesio.Learning.Application.DependencyInjection).Assembly);
builder.Services.ConfigureBuildingBlockInfrastructure();
builder.Services.AddBuildingBlocksPresentation();
builder.Services.AddRedisCache(redisConnectionString, redisInstanceName);
builder.Services.Configure<OutboxDispatchOptions>(
    builder.Configuration.GetSection(OutboxDispatchOptions.SectionName));
builder.Services.AddSmtpEmailSender(options =>
    builder.Configuration.GetSection(SmtpEmailOptions.SectionName).Bind(options));

// 2. Shared Academy database resolver (per-request Data Plane routing) & composite Academy permission catalog
builder.Services.AddScoped<ConfigurationAcademyConnectionStringProvider>();
builder.Services.AddScoped<IAcademyConnectionStringProvider>(sp => sp.GetRequiredService<ConfigurationAcademyConnectionStringProvider>());
builder.Services.AddScoped<IAcademyDatabaseResolver>(sp => sp.GetRequiredService<ConfigurationAcademyConnectionStringProvider>());
builder.Services.AddSingleton<Cohesio.IAM.Application.Academy.Authentication.IAcademyPermissionCatalogProvider, CompositeAcademyPermissionCatalogProvider>();

// 3. Standalone Clean Architecture Modules (Application + Infrastructure)
// IAM (Platform, Tenant, Academy)
builder.Services.AddIamApplication();
builder.Services.AddPlatformIamInfrastructure(controlPlaneConnectionString);
builder.Services.AddTenantIamInfrastructure(controlPlaneConnectionString);
builder.Services.AddAcademyIamInfrastructure();

// Control Plane Business Modules (Tenancy also registers the authoritative IAcademyBranchValidator)
builder.Services.AddTenancyApplication();
builder.Services.AddTenancyInfrastructure(controlPlaneConnectionString);

builder.Services.AddBillingApplication();
builder.Services.AddBillingInfrastructure(controlPlaneConnectionString);
builder.Services.AddScoped<ITenantUsageProvider, TenantUsageProvider>();

// Academy Data Plane LMS Modules
builder.Services.AddPeopleApplication();
builder.Services.AddPeopleInfrastructure();

builder.Services.AddCatalogApplication();
builder.Services.AddCatalogInfrastructure();

builder.Services.AddOfferingsApplication();
builder.Services.AddOfferingsInfrastructure();

builder.Services.AddLearningApplication();
builder.Services.AddLearningInfrastructure();

// 4. CORS for React / SPA frontends (supports HttpOnly refresh cookies via AllowCredentials)
var allowedOrigins = builder.Configuration.GetSection("Cohesio:Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
builder.Services.AddCors(options =>
{
    options.AddPolicy("CohesioFrontend", policy =>
    {
        if (allowedOrigins.Length > 0)
        {
            policy.WithOrigins(allowedOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod()
                .AllowCredentials()
                .WithExposedHeaders("X-Correlation-Id", "X-Request-Id", "Idempotency-Replayed");
        }
        else if (builder.Environment.IsDevelopment())
        {
            policy.WithOrigins("http://localhost:5173", "http://localhost:3000")
                .AllowAnyHeader()
                .AllowAnyMethod()
                .AllowCredentials()
                .WithExposedHeaders("X-Correlation-Id", "X-Request-Id", "Idempotency-Replayed");
        }
    });
});

if (builder.Environment.IsDevelopment())
{
    builder.Services.Configure<DevelopmentSeedOptions>(
        builder.Configuration.GetSection(DevelopmentSeedOptions.SectionName));
}

builder.Services.AddIamAuthentication(
    options => builder.Configuration.GetSection(IamJwtOptions.SectionName).Bind(options),
    external => builder.Configuration.GetSection(ExternalAuthOptions.SectionName).Bind(external),
    email =>
    {
        builder.Configuration.GetSection(AuthEmailOptions.SectionName).Bind(email);
        if (!builder.Environment.IsDevelopment())
            email.LogTokensInDevelopment = false;
    });

// 5. OpenAPI 3.1 + Scalar Interactive API Reference
builder.Services.AddOpenApi("v1", options =>
{
    options.AddDocumentTransformer<BearerSecuritySchemeTransformer>();
});

// 6. Health Checks (PostgreSQL Control Plane, PostgreSQL Academy DB, Redis)
builder.Services.AddHealthChecks()
    .AddCheck("postgres-control-plane", new PostgreSqlHealthCheck(controlPlaneConnectionString, "control_plane"))
    .AddCheck("postgres-academy", new PostgreSqlHealthCheck(academyDefaultConnectionString, "academy_default"))
    .AddCheck<RedisHealthCheck>("redis");

var app = builder.Build();

app.UseBuildingBlocksPresentation();
app.UseSerilogRequestLogging(options =>
{
    options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
    {
        if (httpContext.Items.TryGetValue("X-Correlation-Id", out var correlationId) && correlationId is not null)
            diagnosticContext.Set("CorrelationId", correlationId);

        if (httpContext.Items.TryGetValue("X-Request-Id", out var requestId) && requestId is not null)
            diagnosticContext.Set("RequestId", requestId);
    };
});
app.UseCors("CohesioFrontend");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    await DevelopmentDatabaseMigrator.ApplyMigrationsAsync(app.Services);
    await DevelopmentIamSeeder.SeedAsync(app.Services);
    await DevelopmentLmsSeeder.SeedAsync(app.Services);

    app.MapOpenApi();
    app.MapScalarApiReference(options =>
    {
        options.WithTitle("Cohesio API Reference")
            .WithTheme(ScalarTheme.Purple)
            .WithDefaultHttpClient(ScalarTarget.CSharp, ScalarClient.HttpClient);
    });
}

app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = async (httpContext, report) =>
    {
        httpContext.Response.ContentType = "application/json";
        var payload = new
        {
            status = report.Status.ToString(),
            totalDurationMs = Math.Round(report.TotalDuration.TotalMilliseconds, 2),
            checks = report.Entries.ToDictionary(
                kvp => kvp.Key,
                kvp => new
                {
                    status = kvp.Value.Status.ToString(),
                    description = kvp.Value.Description,
                    durationMs = Math.Round(kvp.Value.Duration.TotalMilliseconds, 2)
                })
        };

        await httpContext.Response.WriteAsync(JsonSerializer.Serialize(payload));
    }
}).AllowAnonymous();

// 7. Thin Presentation Minimal API endpoints for all 7 standalone modules
app.MapIamEndpoints();
app.MapTenancyEndpoints();
app.MapBillingEndpoints();
app.MapPeopleEndpoints();
app.MapCatalogEndpoints();
app.MapOfferingsEndpoints();
app.MapLearningEndpoints();

app.Run();

/// <summary>Partial entry point exposed for host integration tests.</summary>
public partial class Program;
