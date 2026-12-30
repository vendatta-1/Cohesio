using System;
using System.Linq;
using System.Text.Json;
using Cohesio.Api.Development;
using Cohesio.Api.Health;
using Cohesio.Api.OpenApi;
using Cohesio.Api.Providers;
using Cohesio.BuildingBlocks.Application;
using Cohesio.BuildingBlocks.Application.Abstractions.Outbox;
using Cohesio.BuildingBlocks.Application.Behaviors;
using Cohesio.BuildingBlocks.Infrastructure;
using Cohesio.BuildingBlocks.Infrastructure.Caching;
using Cohesio.BuildingBlocks.Infrastructure.Email;
using Cohesio.BuildingBlocks.Presentation;
using Cohesio.IAM.Application;
using Cohesio.IAM.Application.Academy.Abstractions;
using Cohesio.IAM.Application.Authentication;
using Cohesio.IAM.Infrastructure;
using Cohesio.IAM.Infrastructure.Academy.Persistence;
using Cohesio.IAM.Infrastructure.Authentication;
using Cohesio.IAM.Presentation;
using MediatR;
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

// 1. BuildingBlocks Application, Infrastructure, distributed Redis cache, and shared HTTP presentation
builder.Services.AddBuildingBlocksApplication(
    options => builder.Configuration.GetSection($"Cohesio:{PerformanceOptions.SectionName}").Bind(options),
    typeof(Cohesio.IAM.Application.DependencyInjection).Assembly);
builder.Services.ConfigureBuildingBlockInfrastructure();
builder.Services.AddBuildingBlocksPresentation();
builder.Services.AddRedisCache(redisConnectionString, redisInstanceName);
builder.Services.Configure<OutboxDispatchOptions>(
    builder.Configuration.GetSection(OutboxDispatchOptions.SectionName));
builder.Services.AddSmtpEmailSender(options =>
    builder.Configuration.GetSection(SmtpEmailOptions.SectionName).Bind(options));

// 3. IAM module composition (Application, isolated Platform/Tenant/Academy Infrastructure & Auth)
builder.Services.AddScoped<IAcademyConnectionStringProvider, ConfigurationAcademyConnectionStringProvider>();
builder.Services.AddScoped<IAcademyBranchValidator, HostAcademyBranchValidator>();

builder.Services.AddIamApplication();
builder.Services.AddPlatformIamInfrastructure(controlPlaneConnectionString);
builder.Services.AddTenantIamInfrastructure(controlPlaneConnectionString);
builder.Services.AddAcademyIamInfrastructure();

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

// 4. OpenAPI 3.1 + Scalar Interactive API Reference
builder.Services.AddOpenApi("v1", options =>
{
    options.AddDocumentTransformer<BearerSecuritySchemeTransformer>();
});

// 5. Health Checks (PostgreSQL Control Plane, PostgreSQL Academy DB, Redis)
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
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    await DevelopmentIamSeeder.SeedAsync(app.Services);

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

app.MapIamEndpoints();

app.Run();

/// <summary>Partial entry point exposed for host integration tests.</summary>
public partial class Program;
