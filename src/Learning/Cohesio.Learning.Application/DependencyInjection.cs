using System;
using Cohesio.Learning.Application.Enrollments;
using Cohesio.Learning.Application.Progress;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Cohesio.Learning.Application;

/// <summary>Registers MediatR handlers and FluentValidation validators for Learning &amp; Enrollment.</summary>
public static class DependencyInjection
{
    /// <summary>Adds Learning Application services to <paramref name="services"/>.</summary>
    public static IServiceCollection AddLearningApplication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly));
        services.AddScoped<IValidator<EnrollInCohortCommand>, EnrollInCohortCommandValidator>();
        services.AddScoped<IValidator<UpdateLessonProgressCommand>, UpdateLessonProgressCommandValidator>();
        return services;
    }
}
