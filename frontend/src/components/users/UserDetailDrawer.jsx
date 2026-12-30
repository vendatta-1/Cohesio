import React, { useEffect, useMemo, useState } from 'react';
import { useDispatch, useSelector } from 'react-redux';
import DetailDrawer from '../common/DetailDrawer';
import StatusPill from '../common/StatusPill';
import CopyIdChip from '../common/CopyIdChip';
import ConfirmModal from '../common/ConfirmModal';
import {
  createMembershipThunk,
  fetchUserAssignmentsThunk,
  transitionMembershipLifecycleThunk,
  transitionUserLifecycleThunk,
} from '../../features/users/usersSlice';
import { assignRoleThunk, revokeRoleAssignmentThunk } from '../../features/roles/rolesSlice';
import { pushToast } from '../../features/ui/uiSlice';
import { iamApi } from '../../api/iamApi';
import { extractApiError } from '../../api/axiosClient';
import { resolveStatusLabel, SCOPE_OPTIONS } from '../../constants/iamConstants';
import { formatUtc } from '../../utils/formatters';

export default function UserDetailDrawer({ user, open, onClose }) {
  const dispatch = useDispatch();
  const { context, tenantId, academyId } = useSelector((s) => s.auth);
  const { memberships, assignmentsBySubject, submitting } = useSelector((s) => s.users);
  const { items: roles, submitting: roleSubmitting } = useSelector((s) => s.roles);

  const [selectedRoleId, setSelectedRoleId] = useState('');
  const [scopeType, setScopeType] = useState(1);
  const [scopeId, setScopeId] = useState('');
  const [confirmState, setConfirmState] = useState(null);
  const [resendingEmail, setResendingEmail] = useState(false);

  const userMembership = useMemo(() => {
    if (!user || context === 'platform') return null;
    if (context === 'tenant') {
      return memberships.find((m) => m.tenantAccountId === user.id) || null;
    }
    return memberships.find((m) => m.academyAccountId === user.id) || null;
  }, [user, context, memberships]);

  const subjectId = context === 'platform' ? user?.id : userMembership?.id;
  const assignments = subjectId ? assignmentsBySubject[subjectId] || [] : [];

  useEffect(() => {
    if (open && subjectId) {
      dispatch(fetchUserAssignmentsThunk(subjectId));
    }
  }, [open, subjectId, dispatch]);

  useEffect(() => {
    setScopeType(1);
    setScopeId(context === 'tenant' ? tenantId : context === 'academy' ? academyId : '');
    if (roles.length > 0 && !selectedRoleId) {
      setSelectedRoleId(roles[0].id);
    }
  }, [context, tenantId, academyId, roles, selectedRoleId]);

  if (!user) return null;

  const displayName =
    user.displayName || user.loginIdentifier || user.email || user.contactEmail || user.id;
  const email = user.email || user.contactEmail || user.loginIdentifier || null;
  const statusName = resolveStatusLabel(user.status, 'account', context);
  const membershipStatusName = userMembership
    ? resolveStatusLabel(userMembership.status, 'membership', context)
    : null;
  const scopeChoices = SCOPE_OPTIONS[context] || [];
  const activeScopeMeta = scopeChoices.find((s) => s.value === Number(scopeType)) || scopeChoices[0];

  const roleMap = new Map(roles.map((r) => [r.id, r]));

  const handleQuickAssign = async (e) => {
    e.preventDefault();
    if (!subjectId || !selectedRoleId) return;
    await dispatch(
      assignRoleThunk({
        subjectId,
        roleId: selectedRoleId,
        scopeType: Number(scopeType),
        scopeId: activeScopeMeta?.requiresScopeId ? scopeId.trim() || null : null,
        effectiveUntilUtc: null,
      })
    );
  };

  const handleResendVerification = async () => {
    if (!email) return;
    setResendingEmail(true);
    try {
      await iamApi.resendEmailVerification({ context, academyId, email });
      dispatch(
        pushToast({
          variant: 'info',
          title: 'Verification email queued',
          message: `Sent a fresh confirmation link to ${email}. Inspect Mailpit at http://localhost:8025.`,
        })
      );
    } catch (err) {
      const parsed = extractApiError(err);
      dispatch(pushToast({ variant: 'danger', title: parsed.title, message: parsed.detail }));
    } finally {
      setResendingEmail(false);
    }
  };

  const executeConfirmedAction = async (reason) => {
    if (!confirmState) return;
    const { kind, action, targetId } = confirmState;
    setConfirmState(null);

    if (kind === 'user') {
      await dispatch(transitionUserLifecycleThunk({ userId: user.id, action }));
    } else if (kind === 'membership') {
      await dispatch(
        transitionMembershipLifecycleThunk({ membershipId: targetId, action, reason })
      );
    } else if (kind === 'assignment') {
      await dispatch(
        revokeRoleAssignmentThunk({ subjectId, assignmentId: targetId, reason })
      );
    }
  };

  return (
    <>
      <DetailDrawer
        open={open}
        title={displayName}
        subtitle={email || 'IAM Identity Inspector'}
        onClose={onClose}
      >
        {/* Summary & Identifiers */}
        <div className="d-flex align-items-center justify-content-between mb-3 pb-3 border-bottom">
          <div className="d-flex align-items-center gap-2">
            <StatusPill status={user.status} kind="account" context={context} />
            {user.emailConfirmed !== undefined && (
              <span
                className={`badge rounded-pill ${
                  user.emailConfirmed ? 'text-bg-light border text-success' : 'text-bg-warning'
                }`}
              >
                <i className={`bi ${user.emailConfirmed ? 'bi-patch-check-fill' : 'bi-envelope-exclamation'} me-1`} />
                {user.emailConfirmed ? 'Email verified' : 'Unverified email'}
              </span>
            )}
          </div>
          <span className="small text-muted tabular-nums">
            Security v{user.securityVersion ?? user.securityStampVersion ?? 1}
          </span>
        </div>

        <div className="row g-2 small mb-4">
          <div className="col-6">
            <div className="text-muted mb-1">Account / Operator ID</div>
            <CopyIdChip value={user.id} />
          </div>
          <div className="col-6">
            <div className="text-muted mb-1">Identity User ID</div>
            <CopyIdChip value={user.identityUserId} />
          </div>
          <div className="col-6">
            <div className="text-muted mb-1">Created (UTC)</div>
            <div className="fw-medium">{formatUtc(user.createdAtUtc)}</div>
          </div>
          <div className="col-6">
            <div className="text-muted mb-1">Activated / Suspended</div>
            <div className="fw-medium">
              {user.suspendedAtUtc
                ? `Suspended ${formatUtc(user.suspendedAtUtc)}`
                : user.activatedAtUtc
                  ? formatUtc(user.activatedAtUtc)
                  : '—'}
            </div>
          </div>
        </div>

        {/* Account Lifecycle Actions */}
        <div className="coh-card p-3 mb-4">
          <div className="d-flex align-items-center justify-content-between mb-2">
            <span className="small fw-semibold text-uppercase text-muted">Account Lifecycle</span>
            <span className="small text-muted">Revokes Redis sessions on suspend/deactivate</span>
          </div>
          <div className="d-flex flex-wrap gap-2">
            {statusName === 'Pending' && email && (
              <button
                type="button"
                className="btn btn-outline-primary btn-sm"
                disabled={resendingEmail}
                onClick={handleResendVerification}
              >
                <i className="bi bi-envelope-arrow-up me-1" />
                {resendingEmail ? 'Sending...' : 'Resend Verification Email'}
              </button>
            )}
            {statusName === 'Pending' && (
              <button
                type="button"
                className="btn btn-success btn-sm"
                disabled={submitting}
                onClick={() =>
                  setConfirmState({
                    kind: 'user',
                    action: 'activate',
                    title: 'Activate account?',
                    message: `Allow ${displayName} to sign in and exercise assigned roles.`,
                    confirmLabel: 'Activate',
                    confirmVariant: 'success',
                  })
                }
              >
                <i className="bi bi-check-circle me-1" /> Activate
              </button>
            )}
            {statusName === 'Active' && (
              <button
                type="button"
                className="btn btn-outline-warning btn-sm"
                disabled={submitting}
                onClick={() =>
                  setConfirmState({
                    kind: 'user',
                    action: 'suspend',
                    title: 'Suspend account?',
                    message: `Suspending ${displayName} immediately invalidates all active JWT & refresh sessions in Redis.`,
                    confirmLabel: 'Suspend Account',
                    confirmVariant: 'warning',
                  })
                }
              >
                <i className="bi bi-pause-circle me-1" /> Suspend
              </button>
            )}
            {statusName === 'Suspended' && (
              <button
                type="button"
                className="btn btn-outline-success btn-sm"
                disabled={submitting}
                onClick={() =>
                  setConfirmState({
                    kind: 'user',
                    action: 'reactivate',
                    title: 'Reactivate account?',
                    message: `Restore active status for ${displayName}.`,
                    confirmLabel: 'Reactivate',
                    confirmVariant: 'success',
                  })
                }
              >
                <i className="bi bi-play-circle me-1" /> Reactivate
              </button>
            )}
            {statusName !== 'Deactivated' && (
              <button
                type="button"
                className="btn btn-outline-danger btn-sm"
                disabled={submitting}
                onClick={() =>
                  setConfirmState({
                    kind: 'user',
                    action: 'deactivate',
                    title: 'Deactivate account permanently?',
                    message: `Deactivating ${displayName} terminates all active sessions and prevents future sign-ins.`,
                    confirmLabel: 'Deactivate',
                    confirmVariant: 'danger',
                  })
                }
              >
                <i className="bi bi-slash-circle me-1" /> Deactivate
              </button>
            )}
          </div>
        </div>

        {/* Context Membership (Tenant & Academy only) */}
        {context !== 'platform' && (
          <div className="coh-card p-3 mb-4">
            <div className="d-flex align-items-center justify-content-between mb-2">
              <span className="small fw-semibold text-uppercase text-muted">
                {context === 'tenant' ? 'Tenant Membership' : 'Academy Membership'}
              </span>
              {userMembership && <StatusPill status={userMembership.status} kind="membership" context={context} />}
            </div>

            {userMembership ? (
              <>
                <div className="d-flex align-items-center justify-content-between small mb-3">
                  <div>
                    <span className="text-muted me-2">Membership ID:</span>
                    <CopyIdChip value={userMembership.id} />
                  </div>
                  <span className="text-muted">Joined {formatUtc(userMembership.joinedAtUtc)}</span>
                </div>
                <div className="d-flex flex-wrap gap-2">
                  {membershipStatusName === 'Pending' && (
                    <button
                      type="button"
                      className="btn btn-success btn-sm"
                      onClick={() =>
                        setConfirmState({
                          kind: 'membership',
                          action: 'activate',
                          targetId: userMembership.id,
                          title: 'Activate membership?',
                          message: 'Enables role evaluation under this membership.',
                          confirmLabel: 'Activate',
                          confirmVariant: 'success',
                        })
                      }
                    >
                      Activate
                    </button>
                  )}
                  {membershipStatusName === 'Active' && (
                    <button
                      type="button"
                      className="btn btn-outline-warning btn-sm"
                      onClick={() =>
                        setConfirmState({
                          kind: 'membership',
                          action: 'suspend',
                          targetId: userMembership.id,
                          title: 'Suspend membership?',
                          message: 'Blocks all authorization checks for this membership until reactivated.',
                          confirmLabel: 'Suspend',
                          confirmVariant: 'warning',
                        })
                      }
                    >
                      Suspend
                    </button>
                  )}
                  {membershipStatusName === 'Suspended' && (
                    <button
                      type="button"
                      className="btn btn-outline-success btn-sm"
                      onClick={() =>
                        setConfirmState({
                          kind: 'membership',
                          action: context === 'academy' ? 'activate' : 'reactivate',
                          targetId: userMembership.id,
                          title: 'Reactivate membership?',
                          message: 'Restores active membership status.',
                          confirmLabel: 'Reactivate',
                          confirmVariant: 'success',
                        })
                      }
                    >
                      Reactivate
                    </button>
                  )}
                  {membershipStatusName !== 'Revoked' && (
                    <button
                      type="button"
                      className="btn btn-outline-danger btn-sm"
                      onClick={() =>
                        setConfirmState({
                          kind: 'membership',
                          action: 'revoke',
                          targetId: userMembership.id,
                          title: 'Revoke membership?',
                          message: 'Permanently revokes this context membership and stops role evaluation.',
                          confirmLabel: 'Revoke Membership',
                          confirmVariant: 'danger',
                          requireReason: true,
                        })
                      }
                    >
                      Revoke
                    </button>
                  )}
                </div>
              </>
            ) : (
              <div className="d-flex align-items-center justify-content-between">
                <span className="small text-muted">
                  No membership exists in this context yet. Create one before assigning roles.
                </span>
                <button
                  type="button"
                  className="btn btn-primary btn-sm"
                  onClick={() => dispatch(createMembershipThunk({ accountId: user.id, activateImmediately: true }))}
                >
                  <i className="bi bi-plus-lg me-1" /> Create Membership
                </button>
              </div>
            )}
          </div>
        )}

        {/* Role Assignments */}
        <div className="coh-card p-3">
          <div className="d-flex align-items-center justify-content-between mb-3">
            <span className="small fw-semibold text-uppercase text-muted">
              Role Assignments ({assignments.length})
            </span>
            {subjectId && (
              <button
                type="button"
                className="btn btn-link btn-sm p-0 text-decoration-none"
                onClick={() => dispatch(fetchUserAssignmentsThunk(subjectId))}
              >
                <i className="bi bi-arrow-clockwise me-1" /> Refresh
              </button>
            )}
          </div>

          {!subjectId ? (
            <div className="small text-muted">Create an active membership above to manage role assignments.</div>
          ) : (
            <>
              {assignments.length === 0 ? (
                <div className="small text-muted py-2">No roles currently assigned to this identity.</div>
              ) : (
                <div className="list-group list-group-flush mb-3 border rounded">
                  {assignments.map((a) => {
                    const role = roleMap.get(a.roleId);
                    const aStatus = resolveStatusLabel(a.status, 'assignment', context);
                    return (
                      <div
                        key={a.id}
                        className="list-group-item px-3 py-2 d-flex align-items-center justify-content-between gap-2"
                      >
                        <div className="min-w-0">
                          <div className="fw-semibold small text-truncate">
                            {role ? role.name : <CopyIdChip value={a.roleId} />}
                          </div>
                          <div className="text-muted" style={{ fontSize: '0.75rem' }}>
                            Scope #{a.scopeType}
                            {a.scopeId ? ` · ${a.scopeId.slice(0, 8)}` : ' · Global'}
                            {a.effectiveUntilUtc ? ` · Expires ${formatUtc(a.effectiveUntilUtc)}` : ''}
                          </div>
                        </div>
                        <div className="d-flex align-items-center gap-2 flex-shrink-0">
                          <StatusPill status={a.status} kind="assignment" context={context} />
                          {aStatus !== 'Revoked' && (
                            <button
                              type="button"
                              className="btn btn-outline-danger btn-sm py-0 px-2"
                              title="Revoke assignment"
                              onClick={() =>
                                setConfirmState({
                                  kind: 'assignment',
                                  action: 'revoke',
                                  targetId: a.id,
                                  title: 'Revoke role assignment?',
                                  message: `Remove role '${role?.name || a.roleId}' from ${displayName}.`,
                                  confirmLabel: 'Revoke',
                                  confirmVariant: 'danger',
                                  requireReason: true,
                                })
                              }
                            >
                              <i className="bi bi-x-lg" />
                            </button>
                          )}
                        </div>
                      </div>
                    );
                  })}
                </div>
              )}

              {/* Inline Quick Assign Role */}
              <form onSubmit={handleQuickAssign} className="bg-light border rounded p-3">
                <div className="small fw-semibold mb-2">Assign Role</div>
                <div className="row g-2">
                  <div className="col-12">
                    <select
                      className="form-select form-select-sm"
                      value={selectedRoleId}
                      onChange={(e) => setSelectedRoleId(e.target.value)}
                      required
                    >
                      <option value="">Select role...</option>
                      {roles.map((r) => (
                        <option key={r.id} value={r.id}>
                          {r.name} ({r.code})
                        </option>
                      ))}
                    </select>
                  </div>
                  <div className="col-6">
                    <select
                      className="form-select form-select-sm"
                      value={scopeType}
                      onChange={(e) => setScopeType(Number(e.target.value))}
                    >
                      {scopeChoices.map((sc) => (
                        <option key={sc.value} value={sc.value}>
                          {sc.label}
                        </option>
                      ))}
                    </select>
                  </div>
                  <div className="col-6">
                    <input
                      type="text"
                      className="form-control form-control-sm font-mono"
                      placeholder={activeScopeMeta?.requiresScopeId ? 'Scope GUID' : 'Global (no ID)'}
                      disabled={!activeScopeMeta?.requiresScopeId}
                      value={activeScopeMeta?.requiresScopeId ? scopeId : ''}
                      onChange={(e) => setScopeId(e.target.value)}
                    />
                  </div>
                  <div className="col-12 d-grid mt-2">
                    <button
                      type="submit"
                      className="btn btn-primary btn-sm"
                      disabled={roleSubmitting || !selectedRoleId}
                    >
                      <i className="bi bi-shield-plus me-1" />
                      {roleSubmitting ? 'Assigning...' : 'Assign Role'}
                    </button>
                  </div>
                </div>
              </form>
            </>
          )}
        </div>
      </DetailDrawer>

      <ConfirmModal
        open={Boolean(confirmState)}
        title={confirmState?.title || ''}
        message={confirmState?.message || ''}
        confirmLabel={confirmState?.confirmLabel || 'Confirm'}
        confirmVariant={confirmState?.confirmVariant || 'danger'}
        requireReason={Boolean(confirmState?.requireReason)}
        onCancel={() => setConfirmState(null)}
        onConfirm={executeConfirmedAction}
      />
    </>
  );
}
