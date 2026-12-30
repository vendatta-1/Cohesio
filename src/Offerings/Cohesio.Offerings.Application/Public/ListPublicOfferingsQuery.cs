using System;
using System.Collections.Generic;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.Offerings.Application.Dtos;

namespace Cohesio.Offerings.Application.Public;

/// <summary>Lists all Published offerings and their open Cohorts for an Academy storefront.</summary>
public sealed record ListPublicOfferingsQuery(Guid AcademyId) : IQuery<IReadOnlyList<PublicOfferingDto>>;
