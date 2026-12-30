using System;
using Cohesio.Catalog.Application.Categories;
using Cohesio.Catalog.Application.Courses;
using Cohesio.Catalog.Application.Versions;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Cohesio.Catalog.Application;

/// <summary>Registers MediatR handlers and FluentValidation validators for Catalog &amp; Curriculum.</summary>
public static class DependencyInjection
{
    /// <summary>Adds Catalog Application services to <paramref name="services"/>.</summary>
    public static IServiceCollection AddCatalogApplication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly));
        services.AddScoped<IValidator<CreateCategoryCommand>, CreateCategoryCommandValidator>();
        services.AddScoped<IValidator<CreateCourseCommand>, CreateCourseCommandValidator>();
        services.AddScoped<IValidator<UpdateDraftCurriculumCommand>, UpdateDraftCurriculumCommandValidator>();
        return services;
    }
}
