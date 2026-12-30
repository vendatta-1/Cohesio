using System;
using Cohesio.People.Application.Associations;
using Cohesio.People.Application.Persons;
using Cohesio.People.Application.Self;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Cohesio.People.Application;

/// <summary>Registers MediatR handlers and FluentValidation validators for the People module.</summary>
public static class DependencyInjection
{
    /// <summary>Adds People Application services to <paramref name="services"/>.</summary>
    public static IServiceCollection AddPeopleApplication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly));
        services.AddScoped<IValidator<UpsertMyAcademyProfileCommand>, UpsertMyAcademyProfileCommandValidator>();
        services.AddScoped<IValidator<CreatePersonCommand>, CreatePersonCommandValidator>();
        services.AddScoped<IValidator<LinkPersonToAccountCommand>, LinkPersonToAccountCommandValidator>();
        return services;
    }
}
