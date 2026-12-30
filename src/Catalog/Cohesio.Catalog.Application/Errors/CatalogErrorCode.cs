using Cohesio.BuildingBlocks.Application.Results;

namespace Cohesio.Catalog.Application.Errors;

/// <summary>Machine-readable error code for Catalog &amp; Curriculum.</summary>
public sealed record CatalogErrorCode(string Value) : IErrorCode;
