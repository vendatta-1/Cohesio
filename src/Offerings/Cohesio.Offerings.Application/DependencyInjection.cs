using System;
using Cohesio.Offerings.Application.Availability;
using Cohesio.Offerings.Application.Cohorts;
using Cohesio.Offerings.Application.CourseOfferings;
using Cohesio.Offerings.Application.Instructors;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Cohesio.Offerings.Application;

/// <summary>Registers MediatR handlers and FluentValidation validators for Course Offerings.</summary>
public static class DependencyInjection
{
    /// <summary>Adds Offerings Application services to <paramref name="services"/>.</summary>
    public static IServiceCollection AddOfferingsApplication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly));
        services.AddScoped<IValidator<RequestBranchAvailabilityCommand>, RequestBranchAvailabilityCommandValidator>();
        services.AddScoped<IValidator<CreateCourseOfferingCommand>, CreateCourseOfferingCommandValidator>();
        services.AddScoped<IValidator<AssignOfferingInstructorCommand>, AssignOfferingInstructorCommandValidator>();
        services.AddScoped<IValidator<CreateCohortCommand>, CreateCohortCommandValidator>();
        services.AddScoped<IValidator<ScheduleCohortSessionCommand>, ScheduleCohortSessionCommandValidator>();
        return services;
    }
}
