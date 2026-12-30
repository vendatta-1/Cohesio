using System;
using System.Threading.Tasks;
using Cohesio.Billing.Application.Abstractions;
using Cohesio.Billing.Application.Plans;
using Cohesio.Billing.Application.Subscriptions;
using Cohesio.Billing.Domain;
using Cohesio.Billing.Infrastructure.Persistence;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.BuildingBlocks.Infrastructure;
using Cohesio.BuildingBlocks.Infrastructure.Actors;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Cohesio.Billing.Application.Tests;

/// <summary>Application-layer tests for Billing CQRS handlers and FluentValidation validators.</summary>
public sealed class BillingApplicationTests
{
    [Fact]
    public void CreatePlanCommandValidator_rejects_negative_price_and_empty_code()
    {
        var validator = new CreatePlanCommandValidator();
        Assert.False(validator.Validate(new CreatePlanCommand("", "Plan", null, -5m)).IsValid);
        Assert.True(validator.Validate(new CreatePlanCommand("pro", "Pro Plan", "Desc", 49m)).IsValid);
    }

    [Fact]
    public async Task Plan_creation_and_tenant_subscription_work_end_to_end()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.ConfigureBuildingBlockInfrastructure();
        services.AddDbContext<BillingDbContext>(o => o.UseInMemoryDatabase($"billing-app-{Guid.NewGuid():N}"));
        services.AddBillingApplication();
        services.AddScoped<IBillingRepository, BillingRepository>();
        services.AddScoped<IBillingUnitOfWork, BillingUnitOfWork>();

        await using var sp = services.BuildServiceProvider();
        using var scope = sp.CreateScope();
        var accessor = scope.ServiceProvider.GetRequiredService<IActorContextAccessor>();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();

        using (accessor.BeginScope(new ActorReference(Guid.NewGuid(), ActorType.Human, IdentityContext.Platform)))
        {
            var planId = await sender.Send(new CreatePlanCommand("pro", "Pro", "Pro Plan", 49m, "USD", BillingInterval.Monthly, 3, 5, 500));
            Assert.True(planId.IsSuccess);
        }

        var plans = await sender.Send(new ListPublicPlansQuery());
        Assert.True(plans.IsSuccess);
        Assert.Single(plans.Value);

        var tenantId = Guid.NewGuid();
        using var tenantScope = accessor.BeginScope(new ActorReference(Guid.NewGuid(), ActorType.Human, IdentityContext.Tenant, tenantId));
        var sub = await sender.Send(new SubscribeTenantCommand(plans.Value[0].CurrentVersionId!.Value, false));
        Assert.True(sub.IsSuccess);

        var current = await sender.Send(new GetTenantSubscriptionQuery());
        Assert.True(current.IsSuccess);
        Assert.Equal(SubscriptionStatus.Active, current.Value.Status);
    }
}
