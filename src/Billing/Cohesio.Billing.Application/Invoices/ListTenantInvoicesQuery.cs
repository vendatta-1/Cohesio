using System.Collections.Generic;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.Billing.Application.Invoices;

/// <summary>Query listing all BillingRecords for the active Tenant.</summary>
public sealed record ListTenantInvoicesQuery : IQuery<IReadOnlyList<BillingRecordDto>>;
