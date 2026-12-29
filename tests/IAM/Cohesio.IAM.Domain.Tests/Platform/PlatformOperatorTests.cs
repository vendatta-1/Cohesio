using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Domain.Platform.Operators;
using Cohesio.IAM.Domain.Platform.Operators.Events;

namespace Cohesio.IAM.Domain.Tests.Platform;

public sealed class PlatformOperatorTests
{
    private static readonly DateTimeOffset CreatedAt = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset TransitionAt = new(2026, 12, 2, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_starts_pending_with_utc_audit_and_raises_created_event()
    {
        var actor = CreateActor(ActorType.System, IdentityContext.Platform);
        var identityUserId = PlatformIdentityUserId.New();

        var op = PlatformOperator.Create(
            PlatformOperatorId.New(),
            identityUserId,
            "  Alice Operator  ",
            CreatedAt,
            actor);

        Assert.Equal(PlatformOperatorStatus.PendingActivation, op.Status);
        Assert.False(op.IsEligibleForAuthorization);
        Assert.Equal("Alice Operator", op.DisplayName);
        Assert.Equal(identityUserId, op.IdentityUserId);
        Assert.Equal(CreatedAt, op.CreatedAtUtc);
        Assert.Equal(0L, op.SecurityVersion);
        Assert.IsType<PlatformOperatorCreated>(Assert.Single(op.GetDomainEvents()));
    }

    [Fact]
    public void Lifecycle_transitions_increment_security_version_and_raise_events()
    {
        var op = CreateOperator();
        var actor = CreateActor(ActorType.Human, IdentityContext.Platform);

        op.Activate(TransitionAt, actor);
        Assert.True(op.IsEligibleForAuthorization);

        op.Suspend(TransitionAt.AddDays(1), actor);
        Assert.False(op.IsEligibleForAuthorization);
        Assert.Equal(TransitionAt.AddDays(1), op.SuspendedAtUtc);

        op.Reactivate(TransitionAt.AddDays(2), actor);
        Assert.True(op.IsEligibleForAuthorization);

        op.Deactivate(TransitionAt.AddDays(3), actor);
        Assert.Equal(PlatformOperatorStatus.Deactivated, op.Status);
        Assert.Equal(TransitionAt, op.ActivatedAtUtc);
        Assert.Equal(TransitionAt.AddDays(3), op.DeactivatedAtUtc);
        Assert.Equal(4L, op.SecurityVersion);

        Assert.Collection(
            op.GetDomainEvents(),
            e => Assert.IsType<PlatformOperatorCreated>(e),
            e => Assert.IsType<PlatformOperatorActivated>(e),
            e => Assert.IsType<PlatformOperatorSuspended>(e),
            e => Assert.IsType<PlatformOperatorReactivated>(e),
            e => Assert.IsType<PlatformOperatorDeactivated>(e));
    }

    [Fact]
    public void Invalid_transitions_and_non_platform_actors_are_rejected()
    {
        var op = CreateOperator();
        var platformActor = CreateActor(ActorType.Human, IdentityContext.Platform);
        var tenantActor = CreateActor(ActorType.Human, IdentityContext.Tenant);

        Assert.Throws<DomainRuleViolationException>(() => op.Suspend(TransitionAt, platformActor));
        Assert.Throws<DomainRuleViolationException>(() => op.Reactivate(TransitionAt, platformActor));
        Assert.Throws<DomainRuleViolationException>(() => op.Activate(TransitionAt, tenantActor));

        op.Deactivate(TransitionAt, platformActor);
        Assert.Throws<DomainRuleViolationException>(() => op.Activate(TransitionAt.AddMinutes(1), platformActor));
        Assert.Throws<DomainRuleViolationException>(() => op.UpdateDisplayName("New Name", TransitionAt.AddMinutes(2), platformActor));
    }

    private static PlatformOperator CreateOperator() =>
        PlatformOperator.Create(
            PlatformOperatorId.New(),
            PlatformIdentityUserId.New(),
            "Operator One",
            CreatedAt,
            CreateActor(ActorType.System, IdentityContext.Platform));

    private static ActorReference CreateActor(ActorType type, IdentityContext context) =>
        new(Guid.NewGuid(), type, context, context == IdentityContext.Platform ? null : Guid.NewGuid());
}
