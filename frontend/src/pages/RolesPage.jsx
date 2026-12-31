import React, { useEffect, useMemo, useState } from 'react';
import { useDispatch, useSelector } from 'react-redux';
import {
  clearLastCreatedRole,
  fetchRolesAndPermissionsThunk,
  toggleRolePermissionThunk,
  transitionRoleLifecycleThunk,
} from '../features/roles/rolesSlice';
import { IDENTITY_CONTEXTS, resolveStatusLabel } from '../constants/iamConstants';
import StatusPill from '../components/common/StatusPill';
import CopyIdChip from '../components/common/CopyIdChip';
import AlertBanner from '../components/common/AlertBanner';
import CreateRoleModal from '../components/roles/CreateRoleModal';

function statusText(status) {
  return resolveStatusLabel(status, 'role');
}

export default function RolesPage() {
  const dispatch = useDispatch();
  const { context } = useSelector((s) => s.auth);
  const { items: roles, permissions, loading, mutatingPermissionId, error, lastCreatedId } = useSelector((s) => s.roles);
  const ctxMeta = IDENTITY_CONTEXTS[context];

  const [selectedRoleId, setSelectedRoleId] = useState(null);
  const [roleSearch, setRoleSearch] = useState('');
  const [permSearch, setPermSearch] = useState('');
  const [createOpen, setCreateOpen] = useState(false);

  useEffect(() => {
    dispatch(fetchRolesAndPermissionsThunk());
  }, [dispatch, context]);

  useEffect(() => {
    if (lastCreatedId && roles.some((r) => r.id === lastCreatedId)) {
      setSelectedRoleId(lastCreatedId);
      const t = setTimeout(() => dispatch(clearLastCreatedRole()), 2200);
      return () => clearTimeout(t);
    }
    if (roles.length > 0 && (!selectedRoleId || !roles.some((r) => r.id === selectedRoleId))) {
      setSelectedRoleId(roles[0].id);
    }
    return undefined;
  }, [roles, selectedRoleId, lastCreatedId, dispatch]);

  const filteredRoles = useMemo(() => {
    const q = roleSearch.trim().toLowerCase();
    if (!q) return roles;
    return roles.filter((r) =>
      `${r.name} ${r.code} ${r.description || ''}`.toLowerCase().includes(q)
    );
  }, [roles, roleSearch]);

  const selectedRole = useMemo(
    () => roles.find((r) => r.id === selectedRoleId) || null,
    [roles, selectedRoleId]
  );

  const grantedSet = useMemo(
    () => new Set(selectedRole?.permissionIds || []),
    [selectedRole]
  );

  const groupedPermissions = useMemo(() => {
    const q = permSearch.trim().toLowerCase();
    const groups = new Map();
    for (const p of permissions) {
      if (q && !`${p.code} ${p.name} ${p.description || ''}`.toLowerCase().includes(q)) {
        continue;
      }
      const groupKey = p.module || p.category || p.resource || p.code.split('.')[0] || 'general';
      if (!groups.has(groupKey)) groups.set(groupKey, []);
      groups.get(groupKey).push(p);
    }
    return Array.from(groups.entries()).sort((a, b) => a[0].localeCompare(b[0]));
  }, [permissions, permSearch]);

  const isSystemOrProtected = Boolean(
    selectedRole?.isSystemDefined || selectedRole?.isProtected
  );

  const selectedRoleStatus = selectedRole ? statusText(selectedRole.status) : '';

  return (
    <div>
      {/* Header */}
      <div className="d-flex flex-wrap align-items-center justify-content-between gap-3 mb-4">
        <div>
          <h4 className="fw-bold mb-1">Roles & Permission Matrix</h4>
          <p className="text-muted small mb-0">
            Author custom {ctxMeta.label} roles and toggle fine-grained database permissions in real time.
          </p>
        </div>
        <div className="d-flex gap-2">
          <button
            type="button"
            className="btn btn-light border btn-sm"
            onClick={() => dispatch(fetchRolesAndPermissionsThunk())}
            disabled={loading}
          >
            <i className="bi bi-arrow-clockwise me-1" /> Refresh
          </button>
          <button
            type="button"
            className="btn btn-primary btn-sm px-3"
            onClick={() => setCreateOpen(true)}
          >
            <i className="bi bi-plus-lg me-1" /> Create Role
          </button>
        </div>
      </div>

      {error && <AlertBanner error={error} />}

      {/* Master-Detail Split Pane */}
      <div className="row g-3">
        {/* Left: Role Directory */}
        <div className="col-lg-4">
          <div className="coh-card overflow-hidden">
            <div className="p-3 border-bottom bg-light">
              <div className="input-group input-group-sm">
                <span className="input-group-text bg-white border-end-0 text-muted">
                  <i className="bi bi-search" />
                </span>
                <input
                  type="search"
                  className="form-control border-start-0"
                  placeholder={`Filter ${roles.length} roles...`}
                  value={roleSearch}
                  onChange={(e) => setRoleSearch(e.target.value)}
                />
              </div>
            </div>

            <div style={{ maxHeight: 620, overflowY: 'auto' }}>
              {loading && roles.length === 0 ? (
                <div className="p-4 text-center text-muted small">
                  <span className="spinner-border spinner-border-sm me-2" />
                  Loading roles...
                </div>
              ) : filteredRoles.length === 0 ? (
                <div className="p-4 text-center text-muted small">No roles found.</div>
              ) : (
                filteredRoles.map((r) => {
                  const isSelected = r.id === selectedRoleId;
                  const permCount = r.permissionIds?.length ?? 0;
                  const isSys = r.isSystemDefined || r.isSystemRole || r.origin === 1;
                  return (
                    <div
                      key={r.id}
                      className={`coh-role-item ${isSelected ? 'selected' : ''} ${r.id === lastCreatedId ? 'coh-arise' : ''}`}
                      onClick={() => setSelectedRoleId(r.id)}
                    >
                      <div className="d-flex align-items-center justify-content-between gap-2 mb-1">
                        <span className="fw-semibold small text-dark text-truncate">{r.name}</span>
                        <span className="badge text-bg-light border text-secondary tabular-nums">
                          {permCount} perms
                        </span>
                      </div>
                      <div className="d-flex align-items-center justify-content-between gap-2">
                        <code className="text-muted" style={{ fontSize: '0.74rem' }}>
                          {r.code}
                        </code>
                        <div className="d-flex align-items-center gap-1">
                          {isSys && (
                            <span
                              className="badge bg-dark-subtle text-dark"
                              style={{ fontSize: '0.68rem' }}
                            >
                              System
                            </span>
                          )}
                          <StatusPill status={r.status} kind="role" />
                        </div>
                      </div>
                    </div>
                  );
                })
              )}
            </div>
          </div>
        </div>

        {/* Right: Interactive Permission Matrix */}
        <div className="col-lg-8">
          {!selectedRole ? (
            <div className="coh-card p-5 text-center text-muted">
              <i className="bi bi-shield-lock fs-2 d-block mb-2 opacity-50" />
              Select a role on the left to inspect and configure its permission matrix.
            </div>
          ) : (
            <div className="coh-card overflow-hidden">
              {/* Role Header */}
              <div className="p-3 px-4 border-bottom d-flex flex-wrap align-items-start justify-content-between gap-3">
                <div>
                  <div className="d-flex align-items-center gap-2 mb-1">
                    <h5 className="fw-bold mb-0">{selectedRole.name}</h5>
                    <StatusPill status={selectedRole.status} kind="role" />
                    {isSystemOrProtected && (
                      <span className="badge text-bg-secondary">Protected System Role</span>
                    )}
                  </div>
                  <div className="d-flex flex-wrap align-items-center gap-2 small text-muted">
                    <code>{selectedRole.code}</code>
                    <span>·</span>
                    <CopyIdChip value={selectedRole.id} />
                    <span>·</span>
                    <span className="tabular-nums">
                      <strong>{grantedSet.size}</strong> of <strong>{permissions.length}</strong> permissions enabled
                    </span>
                  </div>
                  {selectedRole.description && (
                    <div className="small text-secondary mt-2">{selectedRole.description}</div>
                  )}
                </div>

                {context !== 'academy' && !isSystemOrProtected && (
                  <div>
                    {selectedRoleStatus === 'Active' ? (
                      <button
                        type="button"
                        className="btn btn-outline-danger btn-sm"
                        onClick={() =>
                          dispatch(
                            transitionRoleLifecycleThunk({
                              roleId: selectedRole.id,
                              action: 'deactivate',
                            })
                          )
                        }
                      >
                        <i className="bi bi-slash-circle me-1" /> Deactivate Role
                      </button>
                    ) : context === 'platform' ? (
                      <button
                        type="button"
                        className="btn btn-outline-success btn-sm"
                        onClick={() =>
                          dispatch(
                            transitionRoleLifecycleThunk({
                              roleId: selectedRole.id,
                              action: 'reactivate',
                            })
                          )
                        }
                      >
                        <i className="bi bi-play-circle me-1" /> Reactivate Role
                      </button>
                    ) : null}
                  </div>
                )}
              </div>

              {/* Permission Search */}
              <div className="px-4 py-2 bg-light border-bottom d-flex align-items-center justify-content-between gap-2">
                <span className="small fw-semibold text-muted text-uppercase">
                  Permission Matrix
                </span>
                <div className="input-group input-group-sm" style={{ maxWidth: 280 }}>
                  <span className="input-group-text bg-white border-end-0 text-muted">
                    <i className="bi bi-funnel" />
                  </span>
                  <input
                    type="search"
                    className="form-control border-start-0"
                    placeholder="Filter permission code..."
                    value={permSearch}
                    onChange={(e) => setPermSearch(e.target.value)}
                  />
                </div>
              </div>

              {/* Grouped Matrix */}
              <div className="p-4" style={{ maxHeight: 540, overflowY: 'auto' }}>
                {groupedPermissions.length === 0 ? (
                  <div className="text-center text-muted small py-4">
                    No permissions match your search.
                  </div>
                ) : (
                  groupedPermissions.map(([groupName, groupPerms]) => {
                    const enabledCount = groupPerms.filter((p) => grantedSet.has(p.id)).length;
                    return (
                      <div key={groupName} className="mb-4">
                        <div className="d-flex align-items-center justify-content-between pb-2 mb-2 border-bottom">
                          <span className="small fw-bold text-uppercase text-dark">
                            {groupName}
                          </span>
                          <span className="small text-muted tabular-nums">
                            {enabledCount} / {groupPerms.length} enabled
                          </span>
                        </div>
                        <div className="row g-2">
                          {groupPerms.map((perm) => {
                            const checked = grantedSet.has(perm.id);
                            const busy = mutatingPermissionId === perm.id;
                            return (
                              <div key={perm.id} className="col-md-6">
                                <label
                                  className={`d-flex align-items-start justify-content-between gap-2 p-2 px-3 rounded border h-100 ${
                                    checked ? 'border-primary bg-primary bg-opacity-10' : 'bg-white'
                                  }`}
                                  style={{ cursor: busy ? 'wait' : 'pointer' }}
                                >
                                  <div className="min-w-0">
                                    <div
                                      className="font-mono fw-semibold text-dark text-truncate"
                                      style={{ fontSize: '0.78rem' }}
                                      title={perm.code}
                                    >
                                      {perm.code}
                                    </div>
                                    <div className="small text-muted" style={{ fontSize: '0.74rem' }}>
                                      {perm.name}
                                    </div>
                                  </div>
                                  <div className="form-check form-switch m-0 flex-shrink-0">
                                    <input
                                      className="form-check-input"
                                      type="checkbox"
                                      role="switch"
                                      checked={checked}
                                      disabled={busy}
                                      onChange={(e) =>
                                        dispatch(
                                          toggleRolePermissionThunk({
                                            roleId: selectedRole.id,
                                            permission: perm,
                                            granted: e.target.checked,
                                          })
                                        )
                                      }
                                    />
                                  </div>
                                </label>
                              </div>
                            );
                          })}
                        </div>
                      </div>
                    );
                  })
                )}
              </div>
            </div>
          )}
        </div>
      </div>

      <CreateRoleModal open={createOpen} onClose={() => setCreateOpen(false)} />
    </div>
  );
}
