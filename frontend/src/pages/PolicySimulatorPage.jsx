import React, { useEffect, useMemo, useState } from 'react';
import { useDispatch, useSelector } from 'react-redux';
import { fetchUsersAndMembershipsThunk } from '../features/users/usersSlice';
import { fetchRolesAndPermissionsThunk } from '../features/roles/rolesSlice';
import { iamApi } from '../api/iamApi';
import { extractApiError } from '../api/axiosClient';
import { DEFAULT_IDS, IDENTITY_CONTEXTS, PERMISSION_CATALOGS, SCOPE_OPTIONS } from '../constants/iamConstants';
import CopyIdChip from '../components/common/CopyIdChip';
import AlertBanner from '../components/common/AlertBanner';

export default function PolicySimulatorPage() {
  const dispatch = useDispatch();
  const { context, tenantId, academyId } = useSelector((s) => s.auth);
  const { items: users, memberships } = useSelector((s) => s.users);
  const { permissions } = useSelector((s) => s.roles);
  const ctxMeta = IDENTITY_CONTEXTS[context];

  const [selectedAccountId, setSelectedAccountId] = useState('');
  const [selectedMembershipId, setSelectedMembershipId] = useState('');
  const [permissionCode, setPermissionCode] = useState('');
  const [scopeType, setScopeType] = useState(1);
  const [scopeId, setScopeId] = useState('');
  const [allowInheritance, setAllowInheritance] = useState(true);

  const [running, setRunning] = useState(false);
  const [error, setError] = useState(null);
  const [decision, setDecision] = useState(null);
  const [history, setHistory] = useState([]);

  useEffect(() => {
    if (users.length === 0) dispatch(fetchUsersAndMembershipsThunk());
    if (permissions.length === 0) dispatch(fetchRolesAndPermissionsThunk());
  }, [dispatch, context]);

  const permissionOptions = useMemo(() => {
    if (permissions.length > 0) return permissions.map((p) => p.code);
    return PERMISSION_CATALOGS[context] || [];
  }, [permissions, context]);

  useEffect(() => {
    setScopeType(1);
    setScopeId(context === 'tenant' ? tenantId : context === 'academy' ? academyId : '');
    setDecision(null);
  }, [context, tenantId, academyId]);

  useEffect(() => {
    if (users.length > 0 && !selectedAccountId) {
      setSelectedAccountId(users[0].id);
    }
  }, [users, selectedAccountId]);

  useEffect(() => {
    if (context === 'platform') {
      setSelectedMembershipId('');
      return;
    }
    const match = memberships.find(
      (m) => m.tenantAccountId === selectedAccountId || m.academyAccountId === selectedAccountId
    );
    setSelectedMembershipId(match?.id || '');
  }, [context, memberships, selectedAccountId]);

  useEffect(() => {
    if (permissionOptions.length > 0 && !permissionCode) {
      setPermissionCode(permissionOptions[0]);
    }
  }, [permissionOptions, permissionCode]);

  const scopeChoices = SCOPE_OPTIONS[context] || [];
  const activeScopeMeta = scopeChoices.find((s) => s.value === Number(scopeType)) || scopeChoices[0];

  const handleScopeChange = (val) => {
    const num = Number(val);
    setScopeType(num);
    if (context === 'academy' && num === 2) setScopeId(DEFAULT_IDS.branchId);
    else if (context === 'academy' && num === 1) setScopeId(academyId);
    else if (context === 'tenant' && num === 1) setScopeId(tenantId);
    else if (context === 'tenant' && num === 2) setScopeId(academyId);
    else if (context === 'platform' && num === 1) setScopeId('');
    else if (context === 'platform' && num === 2) setScopeId(tenantId);
    else if (context === 'platform' && num === 3) setScopeId(academyId);
  };

  const handleEvaluate = async (e) => {
    e.preventDefault();
    setError(null);
    setRunning(true);
    try {
      const res = await iamApi.evaluateAuthorization({
        context,
        tenantId,
        academyId,
        accountId: selectedAccountId,
        membershipId: selectedMembershipId,
        permissionCode,
        scopeType: Number(scopeType),
        scopeId: activeScopeMeta?.requiresScopeId ? scopeId.trim() || null : null,
        allowInheritance,
      });
      const result = res.data;
      const evaluated = {
        ...result,
        permissionCode,
        scopeType,
        scopeId: activeScopeMeta?.requiresScopeId ? scopeId : null,
        timestamp: new Date().toLocaleTimeString(),
      };
      setDecision(evaluated);
      setHistory((prev) => [evaluated, ...prev.slice(0, 7)]);
    } catch (err) {
      setError(extractApiError(err));
    } finally {
      setRunning(false);
    }
  };

  return (
    <div>
      <div className="mb-4">
        <h4 className="fw-bold mb-1">Authorization Policy Simulator</h4>
        <p className="text-muted small mb-0">
          Run live server-side fail-closed authorization evaluations against PostgreSQL role assignments and scope inheritance rules.
        </p>
      </div>

      {error && <AlertBanner error={error} onDismiss={() => setError(null)} />}

      <div className="row g-3">
        {/* Left: Simulation Inputs */}
        <div className="col-lg-5">
          <div className="coh-card">
            <div className="coh-card-header">
              <span className="fw-semibold small">Evaluation Request</span>
              <span className="badge text-bg-light border text-secondary">{ctxMeta.label}</span>
            </div>
            <form onSubmit={handleEvaluate} className="p-4">
              <div className="mb-3">
                <label className="form-label small fw-semibold">{ctxMeta.userEntityLabel}</label>
                <select
                  className="form-select form-select-sm"
                  value={selectedAccountId}
                  onChange={(e) => setSelectedAccountId(e.target.value)}
                  required
                >
                  <option value="">Select identity...</option>
                  {users.map((u) => (
                    <option key={u.id} value={u.id}>
                      {u.displayName || u.loginIdentifier || u.email || u.contactEmail || u.id}
                    </option>
                  ))}
                </select>
              </div>

              {context !== 'platform' && (
                <div className="mb-3">
                  <label className="form-label small fw-semibold">Membership</label>
                  <select
                    className="form-select form-select-sm font-mono"
                    value={selectedMembershipId}
                    onChange={(e) => setSelectedMembershipId(e.target.value)}
                    required
                  >
                    <option value="">Select membership...</option>
                    {memberships.map((m) => (
                      <option key={m.id} value={m.id}>
                        {m.id}
                      </option>
                    ))}
                  </select>
                </div>
              )}

              <div className="mb-3">
                <label className="form-label small fw-semibold">Required Permission Code</label>
                <select
                  className="form-select form-select-sm font-mono"
                  value={permissionCode}
                  onChange={(e) => setPermissionCode(e.target.value)}
                  required
                >
                  {permissionOptions.map((code) => (
                    <option key={code} value={code}>
                      {code}
                    </option>
                  ))}
                </select>
              </div>

              <div className="row g-2 mb-3">
                <div className="col-6">
                  <label className="form-label small fw-semibold">Target Scope Type</label>
                  <select
                    className="form-select form-select-sm"
                    value={scopeType}
                    onChange={(e) => handleScopeChange(e.target.value)}
                  >
                    {scopeChoices.map((sc) => (
                      <option key={sc.value} value={sc.value}>
                        {sc.label}
                      </option>
                    ))}
                  </select>
                </div>
                <div className="col-6">
                  <label className="form-label small fw-semibold">Target Scope ID</label>
                  <input
                    type="text"
                    className="form-control form-control-sm font-mono"
                    disabled={!activeScopeMeta?.requiresScopeId}
                    placeholder={activeScopeMeta?.requiresScopeId ? 'Scope GUID' : 'Global (null)'}
                    value={activeScopeMeta?.requiresScopeId ? scopeId : ''}
                    onChange={(e) => setScopeId(e.target.value)}
                  />
                </div>
              </div>

              <div className="form-check form-switch mb-4">
                <input
                  id="allowInheritanceSwitch"
                  className="form-check-input"
                  type="checkbox"
                  checked={allowInheritance}
                  onChange={(e) => setAllowInheritance(e.target.checked)}
                />
                <label className="form-check-label small" htmlFor="allowInheritanceSwitch">
                  Allow parent-scope inheritance (e.g. Academy-wide covers Branch)
                </label>
              </div>

              <div className="d-grid">
                <button
                  type="submit"
                  className="btn btn-primary btn-sm py-2"
                  disabled={
                    running ||
                    !selectedAccountId ||
                    !permissionCode ||
                    (context !== 'platform' && !selectedMembershipId)
                  }
                >
                  <i className="bi bi-cpu me-2" />
                  {running ? 'Evaluating on Server...' : 'Evaluate Policy Decision'}
                </button>
              </div>
            </form>
          </div>
        </div>

        {/* Right: Server Verdict & Recent Trace */}
        <div className="col-lg-7">
          <div className="coh-card mb-3">
            <div className="coh-card-header">
              <span className="fw-semibold small">Server Verdict</span>
              <span className="small text-muted">Fail-Closed Evaluator</span>
            </div>
            <div className="p-4">
              {!decision ? (
                <div className="text-center py-4 text-muted small">
                  <i className="bi bi-shield-shaded fs-2 d-block mb-2 opacity-50" />
                  Run a policy check to inspect the live server decision and matched role assignment.
                </div>
              ) : (
                <div>
                  <div
                    className={`p-3 rounded border d-flex align-items-center justify-content-between mb-3 ${
                      decision.isAllowed
                        ? 'bg-success bg-opacity-10 border-success'
                        : 'bg-danger bg-opacity-10 border-danger'
                    }`}
                  >
                    <div className="d-flex align-items-center gap-3">
                      <i
                        className={`bi fs-3 ${
                          decision.isAllowed
                            ? 'bi-check-circle-fill text-success'
                            : 'bi-x-octagon-fill text-danger'
                        }`}
                      />
                      <div>
                        <div
                          className={`fw-bold fs-5 ${
                            decision.isAllowed ? 'text-success' : 'text-danger'
                          }`}
                        >
                          {decision.isAllowed ? 'ALLOWED' : 'DENIED'}
                        </div>
                        <div className="small text-dark">{decision.reason || 'Evaluated'}</div>
                      </div>
                    </div>
                    <span className="small text-muted tabular-nums">{decision.timestamp}</span>
                  </div>

                  <div className="row g-3 small">
                    <div className="col-sm-6">
                      <div className="text-muted mb-1">Evaluated Permission</div>
                      <code className="text-dark fw-semibold">{decision.permissionCode}</code>
                    </div>
                    <div className="col-sm-6">
                      <div className="text-muted mb-1">Matched Assignment ID</div>
                      {decision.matchedAssignmentId ? (
                        <CopyIdChip
                          value={
                            typeof decision.matchedAssignmentId === 'object'
                              ? decision.matchedAssignmentId.value
                              : decision.matchedAssignmentId
                          }
                          full
                        />
                      ) : (
                        <span className="text-muted">None (denied)</span>
                      )}
                    </div>
                  </div>
                </div>
              )}
            </div>
          </div>

          {history.length > 0 && (
            <div className="coh-card">
              <div className="coh-card-header">
                <span className="fw-semibold small">Recent Evaluations</span>
                <button
                  type="button"
                  className="btn btn-link btn-sm p-0 text-decoration-none"
                  onClick={() => setHistory([])}
                >
                  Clear
                </button>
              </div>
              <div className="table-responsive">
                <table className="table coh-table mb-0">
                  <thead>
                    <tr>
                      <th>Time</th>
                      <th>Permission</th>
                      <th>Verdict</th>
                      <th>Reason</th>
                    </tr>
                  </thead>
                  <tbody>
                    {history.map((h, i) => (
                      <tr key={`${h.timestamp}-${i}`}>
                        <td className="small text-muted tabular-nums">{h.timestamp}</td>
                        <td>
                          <code className="small">{h.permissionCode}</code>
                        </td>
                        <td>
                          <span
                            className={`badge ${
                              h.isAllowed ? 'text-bg-success' : 'text-bg-danger'
                            }`}
                          >
                            {h.isAllowed ? 'ALLOWED' : 'DENIED'}
                          </span>
                        </td>
                        <td className="small text-muted">{h.reason}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </div>
          )}
        </div>
      </div>
    </div>
  );
}
