using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.Modules.Tests;

/// <summary>Mutable test double for <see cref="ICurrentActor"/> allowing tests to switch Platform, Tenant, and Academy actors.</summary>
public sealed class TestCurrentActor : ICurrentActor
{
    /// <inheritdoc />
    public ActorReference? Actor { get; set; }
}
