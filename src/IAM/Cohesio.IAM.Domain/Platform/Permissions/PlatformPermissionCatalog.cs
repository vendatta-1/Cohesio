namespace Cohesio.IAM.Domain.Platform.Permissions;

/// <summary>
/// Stable Platform IAM permission codes defined in the Platform IAM Authorization Catalog.
/// </summary>
public static class PlatformPermissionCatalog
{
    public const string ConfigurationView = "platform.configuration.view";
    public const string ConfigurationManage = "platform.configuration.manage";
    public const string PoliciesView = "platform.policies.view";
    public const string PoliciesManage = "platform.policies.manage";

    public const string OperatorsView = "platform.operators.view";
    public const string OperatorsCreate = "platform.operators.create";
    public const string OperatorsActivate = "platform.operators.activate";
    public const string OperatorsSuspend = "platform.operators.suspend";
    public const string OperatorsReactivate = "platform.operators.reactivate";
    public const string OperatorsDeactivate = "platform.operators.deactivate";
    public const string OperatorsSecurityView = "platform.operators.security.view";

    public const string RolesView = "platform.roles.view";
    public const string RolesCreate = "platform.roles.create";
    public const string RolesUpdate = "platform.roles.update";
    public const string RolesDeactivate = "platform.roles.deactivate";
    public const string RolesPermissionsManage = "platform.roles.permissions.manage";
    public const string RolesAssign = "platform.roles.assign";
    public const string RolesRevoke = "platform.roles.revoke";
    public const string RolesApprove = "platform.roles.approve";

    public const string DelegationsView = "platform.delegations.view";
    public const string DelegationsCreate = "platform.delegations.create";
    public const string DelegationsSuspend = "platform.delegations.suspend";
    public const string DelegationsRevoke = "platform.delegations.revoke";

    public const string TenantsView = "platform.tenants.view";
    public const string TenantsCreate = "platform.tenants.create";
    public const string TenantsManage = "platform.tenants.manage";
    public const string TenantsSuspend = "platform.tenants.suspend";
    public const string TenantsReactivate = "platform.tenants.reactivate";
    public const string TenantsArchive = "platform.tenants.archive";

    public const string AcademiesView = "platform.academies.view";
    public const string AcademiesCreate = "platform.academies.create";
    public const string AcademiesManage = "platform.academies.manage";
    public const string AcademiesSuspend = "platform.academies.suspend";
    public const string AcademiesReactivate = "platform.academies.reactivate";
    public const string AcademiesArchive = "platform.academies.archive";

    public const string DomainsView = "platform.domains.view";
    public const string DomainsManage = "platform.domains.manage";
    public const string DomainsVerify = "platform.domains.verify";
    public const string DomainsRelease = "platform.domains.release";

    public const string ProvisioningView = "platform.provisioning.view";
    public const string ProvisioningExecute = "platform.provisioning.execute";
    public const string ProvisioningRetry = "platform.provisioning.retry";
    public const string ProvisioningRecover = "platform.provisioning.recover";

    public const string SubscriptionsView = "platform.subscriptions.view";
    public const string SubscriptionsManage = "platform.subscriptions.manage";
    public const string BillingView = "platform.billing.view";
    public const string BillingAdjust = "platform.billing.adjust";
    public const string PaymentsView = "platform.payments.view";
    public const string RefundsRequest = "platform.refunds.request";
    public const string RefundsApprove = "platform.refunds.approve";

    public const string SecurityEventsView = "platform.security.events.view";
    public const string SecurityInvestigationsManage = "platform.security.investigations.manage";
    public const string SecuritySessionsRevoke = "platform.security.sessions.revoke";
    public const string SecurityControlsManage = "platform.security.controls.manage";

    public const string AuditView = "platform.audit.view";
    public const string AuditExport = "platform.audit.export";
    public const string AuditRetentionManage = "platform.audit.retention.manage";

    public const string CustomerDataAccessView = "platform.customer-data-access.view";
    public const string CustomerDataAccessRequest = "platform.customer-data-access.request";
    public const string CustomerDataAccessApprove = "platform.customer-data-access.approve";
    public const string CustomerDataAccessRevoke = "platform.customer-data-access.revoke";
    public const string CustomerDataAccessUse = "platform.customer-data-access.use";

    public const string EmergencyAccessView = "platform.emergency-access.view";
    public const string EmergencyAccessRequest = "platform.emergency-access.request";
    public const string EmergencyAccessApprove = "platform.emergency-access.approve";
    public const string EmergencyAccessActivate = "platform.emergency-access.activate";
    public const string EmergencyAccessRevoke = "platform.emergency-access.revoke";
    public const string EmergencyAccessReview = "platform.emergency-access.review";
}
