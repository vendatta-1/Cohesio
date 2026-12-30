using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.Tenancy.Application.Domains;

/// <summary>Public query resolving an active Academy by verified hostname.</summary>
public sealed record ResolveAcademyByHostnameQuery(string Hostname) : IQuery<ResolvedAcademyDto>;
