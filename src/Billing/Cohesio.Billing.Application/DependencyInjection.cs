using System;
using Cohesio.Billing.Application.Invoices;
using Cohesio.Billing.Application.Plans;
using Cohesio.Billing.Application.Subscriptions;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Cohesio.Billing.Application;

/// <summary>Registers Billing Application MediatR handlers and FluentValidation validators.</summary>
public static class DependencyInjection
{
    public static IServiceCollection AddBillingApplication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly));
        services.AddScoped<IValidator<CreatePlanCommand>, CreatePlanCommandValidator>();
        services.AddScoped<IValidator<PublishPlanVersionCommand>, PublishPlanVersionCommandValidator>();
        services.AddScoped<IValidator<SubscribeTenantCommand>, SubscribeTenantCommandValidator>();
        services.AddScoped<IValidator<RecordPaymentCommand>, RecordPaymentCommandValidator>();
        return services;
    }
}
