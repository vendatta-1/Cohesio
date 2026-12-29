namespace Cohesio.IAM.Domain.Tenant.Permissions;

/// <summary>
/// Stable Tenant IAM permission codes defined in the Tenant IAM Authorization Catalog.
/// </summary>
public static class TenantPermissionCatalog
{
    public const string ProfileRead = "tenant.profile.read";
    public const string ProfileUpdate = "tenant.profile.update";

    public const string MembersRead = "tenant.members.read";
    public const string MembersInvite = "tenant.members.invite";
    public const string MembersActivate = "tenant.members.activate";
    public const string MembersSuspend = "tenant.members.suspend";
    public const string MembersRevoke = "tenant.members.revoke";
    public const string MembersManage = "tenant.members.manage";

    public const string RolesRead = "tenant.roles.read";
    public const string RolesAssign = "tenant.roles.assign";
    public const string RolesRevoke = "tenant.roles.revoke";
    public const string RolesManage = "tenant.roles.manage";

    public const string DelegationsRead = "tenant.delegations.read";
    public const string DelegationsCreate = "tenant.delegations.create";
    public const string DelegationsRevoke = "tenant.delegations.revoke";
    public const string DelegationsManage = "tenant.delegations.manage";

    public const string AcademiesRead = "tenant.academies.read";
    public const string AcademiesProvision = "tenant.academies.provision";
    public const string AcademiesManage = "tenant.academies.manage";
    public const string AcademiesSettingsRead = "tenant.academies.settings.read";
    public const string AcademiesSettingsUpdate = "tenant.academies.settings.update";
    public const string AcademiesAdministratorsRead = "tenant.academies.administrators.read";
    public const string AcademiesAdministratorsInvite = "tenant.academies.administrators.invite";

    public const string BillingRead = "tenant.billing.read";
    public const string BillingManage = "tenant.billing.manage";
    public const string BillingPaymentMethodsManage = "tenant.billing.payment-methods.manage";
    public const string BillingInvoicesRead = "tenant.billing.invoices.read";

    public const string SecurityRead = "tenant.security.read";
    public const string SecurityManage = "tenant.security.manage";
    public const string SecuritySessionsRead = "tenant.security.sessions.read";
    public const string SecuritySessionsRevoke = "tenant.security.sessions.revoke";
    public const string SecurityRecoveryManage = "tenant.security.recovery.manage";

    public const string AuditRead = "tenant.audit.read";
    public const string AuditExport = "tenant.audit.export";
}
