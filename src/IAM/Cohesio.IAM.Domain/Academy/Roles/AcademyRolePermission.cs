using System;
using Cohesio.IAM.Domain.Academy.Permissions;

namespace Cohesio.IAM.Domain.Academy.Roles;

public sealed class AcademyRolePermission
{
    private AcademyRolePermission()
    {
    }

    internal AcademyRolePermission(
        AcademyRoleId academyRoleId,
        AcademyPermissionId academyPermissionId,
        DateTimeOffset createdAtUtc)
    {
        AcademyRoleId = academyRoleId;
        AcademyPermissionId = academyPermissionId;
        CreatedAtUtc = createdAtUtc.ToUniversalTime();
    }

    public AcademyRoleId AcademyRoleId { get; private set; }
    public AcademyPermissionId AcademyPermissionId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
}
