import React, { useEffect, useMemo, useState } from 'react';
import { useDispatch, useSelector } from 'react-redux';
import {
  fetchUserAssignmentsThunk,
  fetchUsersAndMembershipsThunk,
} from '../features/users/usersSlice';
import {
  assignRoleThunk,
  fetchRolesAndPermissionsThunk,
  revokeRoleAssignmentThunk,
} from '../features/roles/rolesSlice';
import { pushToast } from '../features/ui/uiSlice';
import { iamApi } from '../api/iamApi';
import { extractApiError } from '../api/axiosClient';
import { DEFAULT_IDS, IDENTITY_CONTEXTS, resolveStatusLabel, SCOPE_OPTIONS } from '../constants/iamConstants';
import StatusPill from '../components/common/StatusPill';
import CopyIdChip from '../components/common/CopyIdChip';
import ConfirmModal from '../components/common/ConfirmModal';
import AlertBanner from '../components/common/AlertBanner';
import { formatUtc } from '../utils/formatters';

export default function AccessControlPage() {
  const dispatch = useDispatch();
  const { context, tenantId, academyId } = useSelector((s) => s.auth);
  const { items: users, memberships, assignmentsBySubject } = useSelector((s) => s.users);
  const { items: roles, submitting } = useSelector((s) => s.roles);
  const ctxMeta = IDENTITY_CONTEXTS[context];

  const [activeTab, setActiveTab] = useState('assignments');

  // Role Assignment form state
  const [subjectId, setSubjectId] = useState('');
  const [roleId, setRoleId] = useState('');
  const [scopeType, setScopeType] = useState(1);
  const [scopeId, setScopeId] = useState('');
  const [effectiveUntilLocal, setEffectiveUntilLocal] = useState('');
  const [confirmRevoke, setConfirmRevoke] = useState(null);

  // Delegation form state
  const [delegatorId, setDelegatorId] = useState('');
  const [delegateId, setDelegateId] = useState('');
  const [delegatedRoleId, setDelegatedRoleId] = useState('');
  const [delScopeType, setDelScopeType] = useState(1);
  const [delScopeId, setDelScopeId] = useState('');
  const [delUntilLocal, setDelUntilLocal] = useState('');
  const [delSubmitting, setDelSubmitting] = useState(false);
  const [delError, setDelError] = useState(null);
  const [sessionDelegations, setSessionDelegations] = useState([]);
  const [manualRevokeId, setManualRevokeId] = useState('');

  useEffect(() => {
    dispatch(fetchUsersAndMembershipsThunk());
    dispatch(fetchRolesAndPermissionsThunk());
  }, [dispatch, context]);

  // Build selectable subjects (Platform uses operators; Tenant & Academy use memberships linked to accounts)
  const subjects = useMemo(() => {
    if (context === 'platform') {
      return users.map((u) => ({
        id: u.id,
        label: `${u.displayName || u.id} (${resolveStatusLabel(u.status, 'account', context)})`,
      }));
    }
    const accountMap = new Map(users.map((u) => [u.id, u]));
    return memberships.map((m) => {
      const acc = accountMap.get(m.tenantAccountId || m.academyAccountId);
      const name = acc?.displayName || acc?.loginIdentifier || acc?.email || acc?.contactEmail || m.id;
      return {
        id: m.id,
        label: `${name} — Membership ${m.id.slice(0, 8)} (${resolveStatusLabel(m.status, 'membership', context)})`,
      };
    });
  }, [context, users, memberships]);

  useEffect(() => {
    const defaultScope = context === 'tenant' ? tenantId : context === 'academy' ? academyId : '';
    setScopeType(1);
    setScopeId(defaultScope);
    setDelScopeType(1);
    setDelScopeId(defaultScope);
  }, [context, tenantId, academyId]);

  useEffect(() => {
    if (subjects.length > 0 && !subjectId) {
      setSubjectId(subjects[0].id);
    }
    if (subjects.length > 0 && !delegatorId) {
      setDelegatorId(subjects[0].id);
    }
    if (subjects.length > 1 && !delegateId) {
      setDelegateId(subjects[1].id);
    } else if (subjects.length === 1 && !delegateId) {
      setDelegateId(subjects[0].id);
    }
  }, [subjects, subjectId, delegatorId, delegateId]);

  useEffect(() => {
    if (roles.length > 0 && !roleId) setRoleId(roles[0].id);
    if (roles.length > 0 && !delegatedRoleId) setDelegatedRoleId(roles[0].id);
  }, [roles, roleId, delegatedRoleId]);

  useEffect(() => {
    if (subjectId) {
      dispatch(fetchUserAssignmentsThunk(subjectId));
    }
  }, [subjectId, dispatch]);

  const scopeChoices = SCOPE_OPTIONS[context] || [];
  const activeScopeMeta = scopeChoices.find((s) => s.value === Number(scopeType)) || scopeChoices[0];
  const delScopeMeta = scopeChoices.find((s) => s.value === Number(delScopeType)) || scopeChoices[0];
  const roleMap = useMemo(() => new Map(roles.map((r) => [r.id, r])), [roles]);
  const subjectMap = useMemo(() => new Map(subjects.map((s) => [s.id, s])), [subjects]);

  const currentAssignments = subjectId ? assignmentsBySubject[subjectId] || [] : [];

  const handleScopeChange = (val, setterType, setterId) => {
    const num = Number(val);
    setterType(num);
    if (context === 'academy' && num === 2) {
      setterId(DEFAULT_IDS.branchId);
    } else if (context === 'tenant' && num === 1) {
      setterId(tenantId);
    } else if (context === 'tenant' && num === 2) {
      setterId(academyId);
    } else if (context === 'academy' && num === 1) {
      setterId(academyId);
    } else if (context === 'platform' && num === 1) {
      setterId('');
    } else if (context === 'platform' && num === 2) {
      setterId(tenantId);
    } else if (context === 'platform' && num === 3) {
      setterId(academyId);
    }
  };

  const handleAssignSubmit = async (e) => {
    e.preventDefault();
    if (!subjectId || !roleId) return;
    await dispatch(
      assignRoleThunk({
        subjectId,
        roleId,
        scopeType: Number(scopeType),
        scopeId: activeScopeMeta?.requiresScopeId ? scopeId.trim() || null : null,
        effectiveUntilUtc: effectiveUntilLocal ? new Date(effectiveUntilLocal).toISOString() : null,
      })
    );
  };

  const handleCreateDelegation = async (e) => {
    e.preventDefault();
    setDelError(null);
    setDelSubmitting(true);
    try {
      const effectiveUntilUtc = delUntilLocal ? new Date(delUntilLocal).toISOString() : null;
      const finalScopeId = delScopeMeta?.requiresScopeId ? delScopeId.trim() || null : null;

      let payload;
      if (context === 'platform') {
        payload = {
          delegatorOperatorId: delegatorId,
          delegateOperatorId: delegateId,
          allowedRoleId: delegatedRoleId,
          scopeType: Number(delScopeType),
          scopeId: finalScopeId,
          effectiveUntilUtc,
          activateImmediately: true,
        };
      } else if (context === 'tenant') {
        payload = {
          grantingMembershipId: delegatorId,
          delegateMembershipId: delegateId,
          allowedRoleId: delegatedRoleId,
          scopeType: Number(delScopeType),
          scopeId: finalScopeId || tenantId,
          effectiveUntilUtc,
          activateImmediately: true,
        };
      } else {
        payload = {
          delegatorMembershipId: delegatorId,
          delegateMembershipId: delegateId,
          allowedRoleId: delegatedRoleId,
          scopeType: Number(delScopeType),
          scopeId: finalScopeId || academyId,
          effectiveUntilUtc,
          activateImmediately: true,
        };
      }

      const res = await iamApi.createDelegation({ context, tenantId, academyId, payload });
      const createdId = res.data;
      setSessionDelegations((prev) => [
        {
          id: createdId,
          delegatorLabel: subjectMap.get(delegatorId)?.label || delegatorId,
          delegateLabel: subjectMap.get(delegateId)?.label || delegateId,
          roleName: roleMap.get(delegatedRoleId)?.name || delegatedRoleId,
          scopeType: delScopeType,
          scopeId: finalScopeId,
          effectiveUntilUtc,
          status: 'Active',
        },
        ...prev,
      ]);
      dispatch(
        pushToast({
          variant: 'success',
          title: 'Delegation created',
          message: `Time-bounded delegation ${String(createdId).slice(0, 8)} is now active.`,
        })
      );
    } catch (err) {
      setDelError(extractApiError(err));
    } finally {
      setDelSubmitting(false);
    }
  };

  const handleRevokeDelegation = async (delegationId, reason = 'Revoked from IAM Console') => {
    if (!delegationId) return;
    setDelError(null);
    try {
      await iamApi.revokeDelegation({ context, academyId, delegationId, reason });
      setSessionDelegations((prev) =>
        prev.map((d) => (d.id === delegationId ? { ...d, status: 'Revoked' } : d))
      );
      setManualRevokeId('');
      dispatch(
        pushToast({
          variant: 'warning',
          title: 'Delegation revoked',
          message: `Delegation ${String(delegationId).slice(0, 8)} revoked cleanly.`,
        })
      );
    } catch (err) {
      setDelError(extractApiError(err));
    }
  };

  return (
    <div>
      <div className="d-flex flex-wrap align-items-center justify-content-between gap-3 mb-4">
        <div>
          <h4 className="fw-bold mb-1">Scoped Access & Delegations</h4>
          <p className="text-muted small mb-0">
            Bind roles to exact {ctxMeta.label} scopes (global, tenant, academy, or branch) and grant time-bounded administrative delegations.
          </p>
        </div>
        <div className="btn-group btn-group-sm">
          <button
            type="button"
            className={`btn ${activeTab === 'assignments' ? 'btn-dark' : 'btn-light border'}`}
            onClick={() => setActiveTab('assignments')}
          >
            <i className="bi bi-person-badge me-1" /> Role Assignments
          </button>
          <button
            type="button"
            className={`btn ${activeTab === 'delegations' ? 'btn-dark' : 'btn-light border'}`}
            onClick={() => setActiveTab('delegations')}
          >
            <i className="bi bi-arrow-left-right me-1" /> Delegations
          </button>
        </div>
      </div>

      {activeTab === 'assignments' ? (
        <div className="row g-3">
          {/* Left: Assignment Wizard */}
          <div className="col-lg-5">
            <div className="coh-card">
              <div className="coh-card-header">
                <span className="fw-semibold small">Assign Scoped Role</span>
                <span className="badge text-bg-light border text-secondary">{ctxMeta.label}</span>
              </div>
              <form onSubmit={handleAssignSubmit} className="p-4">
                <div className="mb-3">
                  <label className="form-label small fw-semibold">
                    {context === 'platform' ? 'Target Platform Operator' : 'Target Active Membership'}
                  </label>
                  <select
                    className="form-select form-select-sm"
                    value={subjectId}
                    onChange={(e) => setSubjectId(e.target.value)}
                    required
                  >
                    <option value="">Select identity...</option>
                    {subjects.map((s) => (
                      <option key={s.id} value={s.id}>
                        {s.label}
                      </option>
                    ))}
                  </select>
                </div>

                <div className="mb-3">
                  <label className="form-label small fw-semibold">Role</label>
                  <select
                    className="form-select form-select-sm"
                    value={roleId}
                    onChange={(e) => setRoleId(e.target.value)}
                    required
                  >
                    <option value="">Select role...</option>
                    {roles.map((r) => (
                      <option key={r.id} value={r.id}>
                        {r.name} ({r.code}) — {r.permissionIds?.length ?? 0} perms
                      </option>
                    ))}
                  </select>
                </div>

                <div className="row g-2 mb-3">
                  <div className="col-6">
                    <label className="form-label small fw-semibold">Scope Boundary</label>
                    <select
                      className="form-select form-select-sm"
                      value={scopeType}
                      onChange={(e) => handleScopeChange(e.target.value, setScopeType, setScopeId)}
                    >
                      {scopeChoices.map((sc) => (
                        <option key={sc.value} value={sc.value}>
                          {sc.label}
                        </option>
                      ))}
                    </select>
                  </div>
                  <div className="col-6">
                    <label className="form-label small fw-semibold">Scope ID</label>
                    <input
                      type="text"
                      className="form-control form-control-sm font-mono"
                      disabled={!activeScopeMeta?.requiresScopeId}
                      placeholder={activeScopeMeta?.requiresScopeId ? 'Target GUID' : 'Global (null)'}
                      value={activeScopeMeta?.requiresScopeId ? scopeId : ''}
                      onChange={(e) => setScopeId(e.target.value)}
                    />
                  </div>
                </div>

                <div className="mb-4">
                  <label className="form-label small fw-semibold">
                    Expiration <span className="text-muted fw-normal">(optional, UTC)</span>
                  </label>
                  <input
                    type="datetime-local"
                    className="form-control form-control-sm"
                    value={effectiveUntilLocal}
                    onChange={(e) => setEffectiveUntilLocal(e.target.value)}
                  />
                  <div className="form-text small">
                    Leave blank for a permanent assignment until explicitly revoked.
                  </div>
                </div>

                <div className="d-grid">
                  <button
                    type="submit"
                    className="btn btn-primary btn-sm py-2"
                    disabled={submitting || !subjectId || !roleId}
                  >
                    <i className="bi bi-shield-check me-2" />
                    {submitting ? 'Assigning Role...' : 'Create Scoped Role Assignment'}
                  </button>
                </div>
              </form>
            </div>
          </div>

          {/* Right: Live Assignments for Selected Subject */}
          <div className="col-lg-7">
            <div className="coh-card">
              <div className="coh-card-header">
                <div>
                  <span className="fw-semibold small">Current Assignments for Selected Identity</span>
                  <div className="small text-muted">
                    {subjectMap.get(subjectId)?.label || 'Select an identity on the left'}
                  </div>
                </div>
                {subjectId && (
                  <button
                    type="button"
                    className="btn btn-light border btn-sm"
                    onClick={() => dispatch(fetchUserAssignmentsThunk(subjectId))}
                  >
                    <i className="bi bi-arrow-clockwise" />
                  </button>
                )}
              </div>

              <div className="table-responsive">
                <table className="table coh-table mb-0">
                  <thead>
                    <tr>
                      <th>Role</th>
                      <th>Scope</th>
                      <th>Status</th>
                      <th>Expires</th>
                      <th className="text-end">Action</th>
                    </tr>
                  </thead>
                  <tbody>
                    {currentAssignments.length === 0 ? (
                      <tr>
                        <td colSpan="5" className="text-center py-5 text-muted small">
                          No role assignments recorded for this identity yet.
                        </td>
                      </tr>
                    ) : (
                      currentAssignments.map((a) => {
                        const role = roleMap.get(a.roleId);
                        const st = resolveStatusLabel(a.status, 'assignment', context);
                        return (
                          <tr key={a.id}>
                            <td>
                              <div className="fw-semibold">{role?.name || 'Role'}</div>
                              <code className="small text-muted">{role?.code || a.roleId.slice(0, 8)}</code>
                            </td>
                            <td>
                              <div className="small fw-medium">Scope #{a.scopeType}</div>
                              {a.scopeId ? (
                                <CopyIdChip value={a.scopeId} />
                              ) : (
                                <span className="small text-muted">Global</span>
                              )}
                            </td>
                            <td>
                              <StatusPill status={a.status} kind="assignment" context={context} />
                            </td>
                            <td className="small text-muted tabular-nums">
                              {a.effectiveUntilUtc ? formatUtc(a.effectiveUntilUtc) : 'No expiry'}
                            </td>
                            <td className="text-end">
                              {st !== 'Revoked' ? (
                                <button
                                  type="button"
                                  className="btn btn-outline-danger btn-sm"
                                  onClick={() =>
                                    setConfirmRevoke({
                                      assignmentId: a.id,
                                      roleName: role?.name || a.roleId,
                                    })
                                  }
                                >
                                  Revoke
                                </button>
                              ) : (
                                <span className="small text-muted">Revoked</span>
                              )}
                            </td>
                          </tr>
                        );
                      })
                    )}
                  </tbody>
                </table>
              </div>
            </div>
          </div>
        </div>
      ) : (
        /* Tab 2: Delegations */
        <div className="row g-3">
          <div className="col-lg-5">
            <div className="coh-card">
              <div className="coh-card-header">
                <span className="fw-semibold small">Grant Time-Bounded Delegation</span>
                <span className="badge text-bg-light border text-secondary">Anti-Escalation</span>
              </div>
              <form onSubmit={handleCreateDelegation} className="p-4">
                {delError && <AlertBanner error={delError} onDismiss={() => setDelError(null)} />}

                <div className="mb-3">
                  <label className="form-label small fw-semibold">Delegator (Grantor)</label>
                  <select
                    className="form-select form-select-sm"
                    value={delegatorId}
                    onChange={(e) => setDelegatorId(e.target.value)}
                    required
                  >
                    {subjects.map((s) => (
                      <option key={s.id} value={s.id}>
                        {s.label}
                      </option>
                    ))}
                  </select>
                </div>

                <div className="mb-3">
                  <label className="form-label small fw-semibold">Delegate (Recipient)</label>
                  <select
                    className="form-select form-select-sm"
                    value={delegateId}
                    onChange={(e) => setDelegateId(e.target.value)}
                    required
                  >
                    {subjects.map((s) => (
                      <option key={s.id} value={s.id}>
                        {s.label}
                      </option>
                    ))}
                  </select>
                </div>

                <div className="mb-3">
                  <label className="form-label small fw-semibold">Delegated Role</label>
                  <select
                    className="form-select form-select-sm"
                    value={delegatedRoleId}
                    onChange={(e) => setDelegatedRoleId(e.target.value)}
                    required
                  >
                    {roles.map((r) => (
                      <option key={r.id} value={r.id}>
                        {r.name} ({r.code})
                      </option>
                    ))}
                  </select>
                </div>

                <div className="row g-2 mb-3">
                  <div className="col-6">
                    <label className="form-label small fw-semibold">Scope Boundary</label>
                    <select
                      className="form-select form-select-sm"
                      value={delScopeType}
                      onChange={(e) => handleScopeChange(e.target.value, setDelScopeType, setDelScopeId)}
                    >
                      {scopeChoices.map((sc) => (
                        <option key={sc.value} value={sc.value}>
                          {sc.label}
                        </option>
                      ))}
                    </select>
                  </div>
                  <div className="col-6">
                    <label className="form-label small fw-semibold">Scope ID</label>
                    <input
                      type="text"
                      className="form-control form-control-sm font-mono"
                      disabled={!delScopeMeta?.requiresScopeId}
                      placeholder={delScopeMeta?.requiresScopeId ? 'Target GUID' : 'Global (null)'}
                      value={delScopeMeta?.requiresScopeId ? delScopeId : ''}
                      onChange={(e) => setDelScopeId(e.target.value)}
                    />
                  </div>
                </div>

                <div className="mb-4">
                  <label className="form-label small fw-semibold">Valid Until (optional)</label>
                  <input
                    type="datetime-local"
                    className="form-control form-control-sm"
                    value={delUntilLocal}
                    onChange={(e) => setDelUntilLocal(e.target.value)}
                  />
                </div>

                <div className="d-grid">
                  <button
                    type="submit"
                    className="btn btn-primary btn-sm py-2"
                    disabled={delSubmitting || !delegatorId || !delegateId || !delegatedRoleId}
                  >
                    <i className="bi bi-arrow-left-right me-2" />
                    {delSubmitting ? 'Creating Delegation...' : 'Grant Delegation'}
                  </button>
                </div>
              </form>
            </div>
          </div>

          <div className="col-lg-7">
            <div className="coh-card mb-3">
              <div className="coh-card-header">
                <span className="fw-semibold small">Delegations Created This Session</span>
                <span className="small text-muted tabular-nums">{sessionDelegations.length}</span>
              </div>
              <div className="table-responsive">
                <table className="table coh-table mb-0">
                  <thead>
                    <tr>
                      <th>Delegation ID</th>
                      <th>Role & Scope</th>
                      <th>Delegate</th>
                      <th>Status</th>
                      <th className="text-end">Action</th>
                    </tr>
                  </thead>
                  <tbody>
                    {sessionDelegations.length === 0 ? (
                      <tr>
                        <td colSpan="5" className="text-center py-4 text-muted small">
                          Delegations created in this session will appear here for one-click revocation.
                        </td>
                      </tr>
                    ) : (
                      sessionDelegations.map((d) => (
                        <tr key={d.id}>
                          <td>
                            <CopyIdChip value={d.id} />
                          </td>
                          <td>
                            <div className="fw-semibold small">{d.roleName}</div>
                            <div className="text-muted" style={{ fontSize: '0.74rem' }}>
                              Scope #{d.scopeType}
                            </div>
                          </td>
                          <td className="small text-truncate" style={{ maxWidth: 180 }}>
                            {d.delegateLabel}
                          </td>
                          <td>
                            <StatusPill status={d.status} />
                          </td>
                          <td className="text-end">
                            {d.status !== 'Revoked' && (
                              <button
                                type="button"
                                className="btn btn-outline-danger btn-sm"
                                onClick={() => handleRevokeDelegation(d.id)}
                              >
                                Revoke
                              </button>
                            )}
                          </td>
                        </tr>
                      ))
                    )}
                  </tbody>
                </table>
              </div>
            </div>

            <div className="coh-card p-3">
              <div className="small fw-semibold mb-2">Revoke Existing Delegation by ID</div>
              <div className="input-group input-group-sm">
                <input
                  type="text"
                  className="form-control font-mono"
                  placeholder="Paste delegation GUID to revoke..."
                  value={manualRevokeId}
                  onChange={(e) => setManualRevokeId(e.target.value)}
                />
                <button
                  type="button"
                  className="btn btn-outline-danger"
                  disabled={!manualRevokeId.trim()}
                  onClick={() => handleRevokeDelegation(manualRevokeId.trim())}
                >
                  Revoke Delegation
                </button>
              </div>
            </div>
          </div>
        </div>
      )}

      <ConfirmModal
        open={Boolean(confirmRevoke)}
        title="Revoke role assignment?"
        message={`Revoking '${confirmRevoke?.roleName || ''}' immediately removes these permissions from future authorization checks.`}
        confirmLabel="Revoke Assignment"
        confirmVariant="danger"
        requireReason
        onCancel={() => setConfirmRevoke(null)}
        onConfirm={async (reason) => {
          const target = confirmRevoke;
          setConfirmRevoke(null);
          await dispatch(
            revokeRoleAssignmentThunk({
              subjectId,
              assignmentId: target.assignmentId,
              reason,
            })
          );
        }}
      />
    </div>
  );
}
