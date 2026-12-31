import React, { useEffect, useMemo, useState } from 'react';
import { useDispatch, useSelector } from 'react-redux';
import { clearLastCreatedUser, fetchUsersAndMembershipsThunk } from '../features/users/usersSlice';
import { fetchRolesAndPermissionsThunk } from '../features/roles/rolesSlice';
import { IDENTITY_CONTEXTS, resolveStatusLabel } from '../constants/iamConstants';
import StatusPill from '../components/common/StatusPill';
import CopyIdChip from '../components/common/CopyIdChip';
import AlertBanner from '../components/common/AlertBanner';
import EmptyState from '../components/common/EmptyState';
import { SkeletonTable } from '../components/common/SkeletonLoader';
import ProvisionUserModal from '../components/users/ProvisionUserModal';
import UserDetailDrawer from '../components/users/UserDetailDrawer';
import { formatUtc } from '../utils/formatters';

function getStatusText(status, context) {
  return resolveStatusLabel(status, 'account', context);
}

export default function UsersPage() {
  const dispatch = useDispatch();
  const { context } = useSelector((s) => s.auth);
  const { items, memberships, loading, error, lastCreatedId } = useSelector((s) => s.users);
  const { items: roles } = useSelector((s) => s.roles);
  const ctxMeta = IDENTITY_CONTEXTS[context];

  const [search, setSearch] = useState('');
  const [statusFilter, setStatusFilter] = useState('ALL');
  const [provisionOpen, setProvisionOpen] = useState(false);
  const [inspectedUserId, setInspectedUserId] = useState(null);

  useEffect(() => {
    dispatch(fetchUsersAndMembershipsThunk());
    if (roles.length === 0) {
      dispatch(fetchRolesAndPermissionsThunk());
    }
  }, [dispatch, context]);

  useEffect(() => {
    if (!lastCreatedId) return undefined;
    const t = setTimeout(() => dispatch(clearLastCreatedUser()), 2200);
    return () => clearTimeout(t);
  }, [lastCreatedId, dispatch]);

  const membershipByAccount = useMemo(() => {
    const map = new Map();
    for (const m of memberships) {
      const key = m.tenantAccountId || m.academyAccountId;
      if (key) map.set(key, m);
    }
    return map;
  }, [memberships]);

  const filteredUsers = useMemo(() => {
    const q = search.trim().toLowerCase();
    return items.filter((u) => {
      const statusText = getStatusText(u.status, context);
      if (statusFilter !== 'ALL' && statusText !== statusFilter) return false;
      if (!q) return true;
      const haystack = [
        u.displayName,
        u.email,
        u.contactEmail,
        u.loginIdentifier,
        u.id,
        u.identityUserId,
      ]
        .filter(Boolean)
        .join(' ')
        .toLowerCase();
      return haystack.includes(q);
    });
  }, [items, search, statusFilter, context]);

  const inspectedUser = useMemo(
    () => items.find((u) => u.id === inspectedUserId) || null,
    [items, inspectedUserId]
  );

  const counts = useMemo(() => {
    const c = { ALL: items.length, Active: 0, Pending: 0, Suspended: 0, Deactivated: 0 };
    for (const u of items) {
      const s = getStatusText(u.status, context);
      if (c[s] !== undefined) c[s] += 1;
    }
    return c;
  }, [items, context]);

  return (
    <div>
      {/* Page Header */}
      <div className="d-flex flex-wrap align-items-center justify-content-between gap-3 mb-4">
        <div>
          <h4 className="fw-bold mb-1">
            {context === 'platform'
              ? 'Platform Operators'
              : context === 'tenant'
                ? 'Tenant Accounts & Memberships'
                : 'Academy Accounts & Memberships'}
          </h4>
          <p className="text-muted small mb-0">
            Provision identities, inspect memberships, assign roles, and enforce instant Redis session revocation.
          </p>
        </div>
        <div className="d-flex gap-2">
          <button
            type="button"
            className="btn btn-light border btn-sm"
            onClick={() => dispatch(fetchUsersAndMembershipsThunk())}
            disabled={loading}
          >
            <i className="bi bi-arrow-clockwise me-1" />
            Refresh
          </button>
          <button
            type="button"
            className="btn btn-primary btn-sm px-3"
            onClick={() => setProvisionOpen(true)}
          >
            <i className="bi bi-person-plus me-1" />
            Provision {ctxMeta.userEntityLabel}
          </button>
        </div>
      </div>

      {error && <AlertBanner error={error} />}

      {/* Filter & Search Bar */}
      <div className="coh-card">
        <div className="coh-card-header flex-wrap">
          <div className="d-flex flex-wrap gap-1">
            {['ALL', 'Active', 'Pending', 'Suspended', 'Deactivated'].map((st) => (
              <button
                key={st}
                type="button"
                className={`btn btn-sm ${
                  statusFilter === st ? 'btn-dark' : 'btn-light border text-secondary'
                }`}
                onClick={() => setStatusFilter(st)}
              >
                {st === 'ALL' ? 'All' : st}{' '}
                <span className="opacity-75 ms-1 tabular-nums">{counts[st] ?? 0}</span>
              </button>
            ))}
          </div>

          <div className="input-group input-group-sm" style={{ maxWidth: 300 }}>
            <span className="input-group-text bg-white border-end-0 text-muted">
              <i className="bi bi-search" />
            </span>
            <input
              type="search"
              className="form-control border-start-0"
              placeholder="Search name, email, or ID..."
              value={search}
              onChange={(e) => setSearch(e.target.value)}
            />
          </div>
        </div>

        {/* Table */}
        {loading && items.length === 0 ? (
          <SkeletonTable rows={6} cols={context === 'platform' ? 5 : 6} />
        ) : filteredUsers.length === 0 ? (
          <EmptyState
            icon="bi-people"
            tone="indigo"
            title="No matching identities"
            description="Adjust your search or status filter, or provision a new user account."
            actionLabel={`Provision ${ctxMeta.userEntityLabel}`}
            onAction={() => setProvisionOpen(true)}
          />
        ) : (
        <div className="table-responsive">
          <table className="table coh-table mb-0">
            <thead>
              <tr>
                <th>Identity</th>
                <th>Account ID</th>
                <th>Status</th>
                {context !== 'platform' && <th>Membership</th>}
                <th>Created (UTC)</th>
                <th className="text-end">Inspect</th>
              </tr>
            </thead>
            <tbody>
              {filteredUsers.map((u) => {
                  const membership = membershipByAccount.get(u.id);
                  const primaryLabel =
                    u.displayName || u.loginIdentifier || u.email || u.contactEmail || 'Unnamed Identity';
                  const secondaryLabel =
                    u.email || u.contactEmail || (u.displayName ? u.loginIdentifier : null);

                  return (
                    <tr
                      key={u.id}
                      className={`coh-clickable ${u.id === lastCreatedId ? 'coh-arise' : ''}`}
                      onClick={() => setInspectedUserId(u.id)}
                    >
                      <td>
                        <div className="fw-semibold text-dark">{primaryLabel}</div>
                        {secondaryLabel && (
                          <div className="small text-muted">{secondaryLabel}</div>
                        )}
                      </td>
                      <td>
                        <CopyIdChip value={u.id} />
                      </td>
                      <td>
                        <StatusPill status={u.status} kind="account" context={context} />
                      </td>
                      {context !== 'platform' && (
                        <td>
                          {membership ? (
                            <div className="d-flex align-items-center gap-2">
                              <StatusPill status={membership.status} kind="membership" context={context} />
                              <CopyIdChip value={membership.id} />
                            </div>
                          ) : (
                            <span className="small text-muted fst-italic">No membership</span>
                          )}
                        </td>
                      )}
                      <td className="text-muted small tabular-nums">{formatUtc(u.createdAtUtc)}</td>
                      <td className="text-end">
                        <button
                          type="button"
                          className="btn btn-light border btn-sm"
                          onClick={(e) => {
                            e.stopPropagation();
                            setInspectedUserId(u.id);
                          }}
                        >
                          Manage <i className="bi bi-chevron-right ms-1" />
                        </button>
                      </td>
                    </tr>
                  );
                })}
            </tbody>
          </table>
        </div>
        )}
      </div>

      <ProvisionUserModal open={provisionOpen} onClose={() => setProvisionOpen(false)} />

      <UserDetailDrawer
        user={inspectedUser}
        open={Boolean(inspectedUser)}
        onClose={() => setInspectedUserId(null)}
      />
    </div>
  );
}
