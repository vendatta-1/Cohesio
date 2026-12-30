using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.Billing.Application.Invoices;

/// <summary>Command to record a provider-independent payment settling an unpaid BillingRecord.</summary>
public sealed record RecordPaymentCommand(Guid BillingRecordId, string Provider = "Manual", string? ProviderReference = null) : ICommand<Guid>;
