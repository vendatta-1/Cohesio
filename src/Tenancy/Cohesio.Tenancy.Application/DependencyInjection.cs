using System;
using Cohesio.Tenancy.Application.Academies;
using Cohesio.Tenancy.Application.Branches;
using Cohesio.Tenancy.Application.Domains;
using Cohesio.Tenancy.Application.Tenants;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Cohesio.Tenancy.Application;

/// <summary>Registers Tenancy Application MediatR handlers and FluentValidation validators.</summary>
public static class DependencyInjection
{
    /// <summary>Adds Tenancy Application services.</summary>
    public static IServiceCollection AddTenancyApplication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly));
        services.AddScoped<IValidator<CreateTenantCommand>, CreateTenantCommandValidator>();
        services.AddScoped<IValidator<CreateAcademyCommand>, CreateAcademyCommandValidator>();
        services.AddScoped<IValidator<CreateBranchCommand>, CreateBranchCommandValidator>();
        services.AddScoped<IValidator<RegisterAcademyDomainCommand>, RegisterAcademyDomainCommandValidator>();
        return services;
    }
}
