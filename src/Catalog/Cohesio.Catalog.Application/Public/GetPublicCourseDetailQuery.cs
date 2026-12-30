using System;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.Catalog.Application.Dtos;

namespace Cohesio.Catalog.Application.Public;

/// <summary>Retrieves a Published &amp; Public course by slug along with its active published curriculum outline.</summary>
public sealed record GetPublicCourseDetailQuery(Guid AcademyId, string Slug) : IQuery<PublicCourseDetailDto>;
