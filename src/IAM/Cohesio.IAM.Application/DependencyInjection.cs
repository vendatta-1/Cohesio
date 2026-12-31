using System;
using Cohesio.IAM.Application.Academy.Accounts;
using Cohesio.IAM.Application.Academy.Accounts.Create;
using Cohesio.IAM.Application.Academy.Authentication;
using Cohesio.IAM.Application.Academy.Authorization;
using Cohesio.IAM.Application.Academy.Delegations;
using Cohesio.IAM.Application.Academy.Delegations.Create;
using Cohesio.IAM.Application.Academy.Memberships;
using Cohesio.IAM.Application.Academy.Memberships.Create;
using Cohesio.IAM.Application.Academy.RoleAssignments;
using Cohesio.IAM.Application.Academy.RoleAssignments.Assign;
using Cohesio.IAM.Application.Academy.Roles;
using Cohesio.IAM.Application.Academy.Roles.Create;
using Cohesio.IAM.Application.Platform.Authentication;
using Cohesio.IAM.Application.Platform.Authorization;
using Cohesio.IAM.Application.Platform.Delegations;
using Cohesio.IAM.Application.Platform.Delegations.Create;
using Cohesio.IAM.Application.Platform.Operators;
using Cohesio.IAM.Application.Platform.Operators.Create;
using Cohesio.IAM.Application.Platform.RoleAssignments;
using Cohesio.IAM.Application.Platform.RoleAssignments.Assign;
using Cohesio.IAM.Application.Platform.Roles;
using Cohesio.IAM.Application.Platform.Roles.AddPermission;
using Cohesio.IAM.Application.Platform.Roles.Create;
using Cohesio.IAM.Application.Tenant.Accounts;
using Cohesio.IAM.Application.Tenant.Accounts.Create;
using Cohesio.IAM.Application.Tenant.Authentication;
using Cohesio.IAM.Application.Tenant.Authorization;
using Cohesio.IAM.Application.Tenant.Delegations;
using Cohesio.IAM.Application.Tenant.Delegations.Create;
using Cohesio.IAM.Application.Tenant.Memberships;
using Cohesio.IAM.Application.Tenant.Memberships.Create;
using Cohesio.IAM.Application.Tenant.RoleAssignments;
using Cohesio.IAM.Application.Tenant.RoleAssignments.Assign;
using Cohesio.IAM.Application.Tenant.Roles;
using Cohesio.IAM.Application.Tenant.Roles.Create;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Cohesio.IAM.Application;

/// <summary>
/// Registers IAM Application MediatR handlers, FluentValidation validators, and fail-closed authorization
/// evaluators for all three identity contexts: Platform IAM, Tenant IAM, and Academy IAM.
/// </summary>
public static class DependencyInjection
{
    /// <summary>Adds all IAM Application services to the dependency injection container.</summary>
    public static IServiceCollection AddIamApplication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        var assembly = typeof(DependencyInjection).Assembly;

        services.AddMediatR(config => config.RegisterServicesFromAssembly(assembly));

        // Platform IAM — administration & authorization
        services.AddScoped<IValidator<CreatePlatformOperatorCommand>, CreatePlatformOperatorCommandValidator>();
        services.AddScoped<IValidator<CreatePlatformRoleCommand>, CreatePlatformRoleCommandValidator>();
        services.AddScoped<IValidator<AddPermissionToPlatformRoleCommand>, AddPermissionToPlatformRoleCommandValidator>();
        services.AddScoped<IValidator<AssignPlatformRoleCommand>, AssignPlatformRoleCommandValidator>();
        services.AddScoped<IValidator<CreatePlatformDelegationCommand>, CreatePlatformDelegationCommandValidator>();
        services.AddScoped<IPlatformAuthorizationService, PlatformAuthorizationService>();

        // Platform IAM — authentication
        services.AddScoped<IValidator<SignInPlatformOperatorCommand>, SignInPlatformOperatorCommandValidator>();
        services.AddScoped<IValidator<VerifyPlatformMfaCommand>, VerifyPlatformMfaCommandValidator>();
        services.AddScoped<IValidator<RefreshPlatformSessionCommand>, RefreshPlatformSessionCommandValidator>();
        services.AddScoped<IValidator<ForgotPlatformPasswordCommand>, ForgotPlatformPasswordCommandValidator>();
        services.AddScoped<IValidator<ResetPlatformPasswordCommand>, ResetPlatformPasswordCommandValidator>();
        services.AddScoped<IValidator<ChangePlatformPasswordCommand>, ChangePlatformPasswordCommandValidator>();
        services.AddScoped<IValidator<ConfirmPlatformMfaEnrollmentCommand>, ConfirmPlatformMfaEnrollmentCommandValidator>();
        services.AddScoped<IValidator<DisablePlatformMfaCommand>, DisablePlatformMfaCommandValidator>();
        services.AddScoped<IValidator<ProvisionPlatformOperatorCommand>, ProvisionPlatformOperatorCommandValidator>();

        // Tenant IAM — administration & authorization
        services.AddScoped<IValidator<CreateTenantAccountCommand>, CreateTenantAccountCommandValidator>();
        services.AddScoped<IValidator<CreateTenantMembershipCommand>, CreateTenantMembershipCommandValidator>();
        services.AddScoped<IValidator<CreateTenantRoleCommand>, CreateTenantRoleCommandValidator>();
        services.AddScoped<IValidator<AssignTenantRoleCommand>, AssignTenantRoleCommandValidator>();
        services.AddScoped<IValidator<CreateTenantDelegationCommand>, CreateTenantDelegationCommandValidator>();
        services.AddScoped<ITenantAuthorizationService, TenantAuthorizationService>();

        // Tenant IAM — authentication
        services.AddScoped<IValidator<SignInTenantAccountCommand>, SignInTenantAccountCommandValidator>();
        services.AddScoped<IValidator<VerifyTenantMfaCommand>, VerifyTenantMfaCommandValidator>();
        services.AddScoped<IValidator<RefreshTenantSessionCommand>, RefreshTenantSessionCommandValidator>();
        services.AddScoped<IValidator<ForgotTenantPasswordCommand>, ForgotTenantPasswordCommandValidator>();
        services.AddScoped<IValidator<ResetTenantPasswordCommand>, ResetTenantPasswordCommandValidator>();
        services.AddScoped<IValidator<ChangeTenantPasswordCommand>, ChangeTenantPasswordCommandValidator>();
        services.AddScoped<IValidator<ConfirmTenantMfaEnrollmentCommand>, ConfirmTenantMfaEnrollmentCommandValidator>();
        services.AddScoped<IValidator<DisableTenantMfaCommand>, DisableTenantMfaCommandValidator>();
        services.AddScoped<IValidator<ProvisionTenantAccountCommand>, ProvisionTenantAccountCommandValidator>();
        services.AddScoped<IValidator<BootstrapTenantAdministratorCommand>, BootstrapTenantAdministratorCommandValidator>();
        services.AddScoped<IValidator<SignInTenantWithGoogleCommand>, SignInTenantWithGoogleCommandValidator>();
        services.AddScoped<IValidator<SignInTenantWithGitHubCommand>, SignInTenantWithGitHubCommandValidator>();
        services.AddScoped<IValidator<LinkTenantVerifiedExternalProviderCommand>, LinkTenantVerifiedExternalProviderCommandValidator>();

        // Academy IAM — administration & authorization
        services.AddScoped<IValidator<CreateAcademyAccountCommand>, CreateAcademyAccountCommandValidator>();
        services.AddScoped<IValidator<CreateAcademyMembershipCommand>, CreateAcademyMembershipCommandValidator>();
        services.AddScoped<IValidator<CreateAcademyRoleCommand>, CreateAcademyRoleCommandValidator>();
        services.AddScoped<IValidator<AssignAcademyRoleCommand>, AssignAcademyRoleCommandValidator>();
        services.AddScoped<IValidator<CreateAcademyDelegationCommand>, CreateAcademyDelegationCommandValidator>();
        services.AddScoped<IAcademyAuthorizationService, AcademyAuthorizationService>();

        // Academy IAM — authentication & registration
        services.AddScoped<IValidator<LoginAcademyAccountCommand>, LoginAcademyAccountCommandValidator>();
        services.AddScoped<IValidator<RegisterAcademyStudentCommand>, RegisterAcademyStudentCommandValidator>();
        services.AddScoped<IValidator<VerifyAcademyEmailCommand>, VerifyAcademyEmailCommandValidator>();
        services.AddScoped<IValidator<VerifyAcademyMfaCommand>, VerifyAcademyMfaCommandValidator>();
        services.AddScoped<IValidator<RefreshAcademySessionCommand>, RefreshAcademySessionCommandValidator>();
        services.AddScoped<IValidator<ForgotAcademyPasswordCommand>, ForgotAcademyPasswordCommandValidator>();
        services.AddScoped<IValidator<ResetAcademyPasswordCommand>, ResetAcademyPasswordCommandValidator>();
        services.AddScoped<IValidator<ChangeAcademyPasswordCommand>, ChangeAcademyPasswordCommandValidator>();
        services.AddScoped<IValidator<ConfirmAcademyMfaEnrollmentCommand>, ConfirmAcademyMfaEnrollmentCommandValidator>();
        services.AddScoped<IValidator<DisableAcademyMfaCommand>, DisableAcademyMfaCommandValidator>();
        services.AddScoped<IValidator<ProvisionAcademyAccountCommand>, ProvisionAcademyAccountCommandValidator>();
        services.AddScoped<IValidator<BootstrapAcademyAdministratorCommand>, BootstrapAcademyAdministratorCommandValidator>();
        services.AddScoped<IValidator<LoginAcademyWithGoogleCommand>, LoginAcademyWithGoogleCommandValidator>();
        services.AddScoped<IValidator<LoginAcademyWithGitHubCommand>, LoginAcademyWithGitHubCommandValidator>();
        services.AddScoped<IValidator<LinkAcademyVerifiedExternalProviderCommand>, LinkAcademyVerifiedExternalProviderCommandValidator>();

        return services;
    }
}
