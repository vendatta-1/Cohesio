/**
 * Determines which frontend portal shell and navigation tier a signed-in user belongs to,
 * separating SaaS/Admin governance consoles from white-label Student & Instructor campus portals.
 */

export function hasAcademyPermission(currentUser, code) {
  if (!currentUser || !code) return false;
  const perms = currentUser.permissions || [];
  return perms.some((p) => String(p).toLowerCase() === String(code).toLowerCase());
}

export function hasAnyAcademyPermissionPrefix(currentUser, prefixes = []) {
  if (!currentUser || prefixes.length === 0) return false;
  const perms = currentUser.permissions || [];
  return perms.some((p) => {
    const lower = String(p).toLowerCase();
    return prefixes.some((prefix) => lower.startsWith(prefix.toLowerCase()));
  });
}

export function resolvePortalTier(context, currentUser, myProfile) {
  if (context === 'platform' || context === 'tenant') {
    return 'saas-admin';
  }

  if (context !== 'academy') {
    return 'saas-admin';
  }

  if (!currentUser) {
    return 'loading';
  }

  const roleCodes = (currentUser.roleCodes || []).map((r) => String(r).toLowerCase());
  if (roleCodes.includes('academy_admin') || hasAnyAcademyPermissionPrefix(currentUser, ['iam.'])) {
    return 'academy-admin';
  }

  if (
    Boolean(myProfile?.hasInstructorProfile) ||
    hasAnyAcademyPermissionPrefix(currentUser, ['catalog.', 'offerings.', 'people.persons.'])
  ) {
    return 'instructor';
  }

  return 'student';
}

export function isCampusUser(tier) {
  return tier === 'student' || tier === 'instructor';
}

export function getAcademyInitials(name) {
  if (!name || !String(name).trim()) return 'A';
  const parts = String(name).trim().split(/\s+/).slice(0, 2);
  return parts.map((p) => p[0]?.toUpperCase() || '').join('') || 'A';
}
