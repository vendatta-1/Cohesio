import React, { useEffect, useMemo, useState } from 'react';
import { useDispatch, useSelector } from 'react-redux';
import { fetchSessionsThunk, revokeSessionThunk } from '../features/sessions/sessionsSlice';
import { changePasswordThunk, signOutThunk } from '../features/auth/authSlice';
import { pushToast } from '../features/ui/uiSlice';
import { iamApi } from '../api/iamApi';
import { extractApiError } from '../api/axiosClient';
import { evaluatePasswordStrength, formatUtc, parseUserAgent } from '../utils/formatters';
import CopyIdChip from '../components/common/CopyIdChip';
import StatusPill from '../components/common/StatusPill';
import AlertBanner from '../components/common/AlertBanner';
import ConfirmModal from '../components/common/ConfirmModal';
import AppModal from '../components/common/AppModal';

export default function SecurityPage() {
  const dispatch = useDispatch();
  const { context, academyId, currentUser } = useSelector((s) => s.auth);
  const { items: sessions, loading: sessionsLoading, revokingId, error: sessionsError } = useSelector(
    (s) => s.sessions
  );

  // MFA Enrollment wizard state
  const [mfaStep, setMfaStep] = useState('idle'); // idle | enrolling | confirmed
  const [mfaData, setMfaData] = useState(null);
  const [totpCode, setTotpCode] = useState('');
  const [recoveryCodes, setRecoveryCodes] = useState([]);
  const [mfaBusy, setMfaBusy] = useState(false);
  const [mfaError, setMfaError] = useState(null);
  const [disableMfaOpen, setDisableMfaOpen] = useState(false);
  const [disablePassword, setDisablePassword] = useState('');

  // Change Password state
  const [currentPassword, setCurrentPassword] = useState('');
  const [newPassword, setNewPassword] = useState('');
  const [pwBusy, setPwBusy] = useState(false);
  const [pwError, setPwError] = useState(null);

  // Confirm Sign Out All
  const [confirmSignOutAll, setConfirmSignOutAll] = useState(false);

  useEffect(() => {
    dispatch(fetchSessionsThunk());
  }, [dispatch, context]);

  const pwStrength = useMemo(
    () => evaluatePasswordStrength(newPassword, context),
    [newPassword, context]
  );

  const handleBeginMfa = async () => {
    setMfaError(null);
    setMfaBusy(true);
    try {
      const res = await iamApi.beginMfaEnrollment({ context, academyId });
      setMfaData(res.data);
      setMfaStep('enrolling');
      setTotpCode('');
    } catch (err) {
      setMfaError(extractApiError(err));
    } finally {
      setMfaBusy(false);
    }
  };

  const handleConfirmMfa = async (e) => {
    e.preventDefault();
    setMfaError(null);
    setMfaBusy(true);
    try {
      const res = await iamApi.confirmMfaEnrollment({
        context,
        academyId,
        verificationCode: totpCode.trim(),
      });
      setRecoveryCodes(res.data?.recoveryCodes || []);
      setMfaStep('confirmed');
      dispatch(
        pushToast({
          variant: 'success',
          title: 'Two-Factor Authentication Enabled',
          message: 'Store your one-time recovery codes in a safe password manager.',
        })
      );
    } catch (err) {
      setMfaError(extractApiError(err));
    } finally {
      setMfaBusy(false);
    }
  };

  const handleDisableMfa = async (e) => {
    e.preventDefault();
    setMfaError(null);
    setMfaBusy(true);
    try {
      await iamApi.disableMfa({ context, academyId, currentPassword: disablePassword });
      setDisableMfaOpen(false);
      setDisablePassword('');
      setMfaStep('idle');
      setMfaData(null);
      setRecoveryCodes([]);
      dispatch(
        pushToast({
          variant: 'warning',
          title: 'MFA Disabled',
          message: 'Authenticator app requirement has been removed for your account.',
        })
      );
    } catch (err) {
      setMfaError(extractApiError(err));
    } finally {
      setMfaBusy(false);
    }
  };

  const handleChangePassword = async (e) => {
    e.preventDefault();
    setPwError(null);
    setPwBusy(true);
    const res = await dispatch(changePasswordThunk({ currentPassword, newPassword }));
    setPwBusy(false);
    if (changePasswordThunk.fulfilled.match(res)) {
      setCurrentPassword('');
      setNewPassword('');
      dispatch(fetchSessionsThunk());
    } else {
      setPwError(res.payload);
    }
  };

  const activeSessionCount = sessions.filter((s) => s.isActive).length;

  return (
    <div>
      <div className="mb-4">
        <h4 className="fw-bold mb-1">Security, MFA & Active Sessions</h4>
        <p className="text-muted small mb-0">
          Protect your account with TOTP two-factor authentication, rotate credentials, and revoke active refresh sessions in real time.
        </p>
      </div>

      <div className="row g-3 mb-4">
        {/* Left: TOTP MFA Card */}
        <div className="col-lg-6">
          <div className="coh-card h-100">
            <div className="coh-card-header">
              <div>
                <span className="fw-semibold small">Two-Factor Authentication (TOTP)</span>
                <div className="small text-muted">
                  Compatible with Google Authenticator, 1Password, and Authy
                </div>
              </div>
              <i className="bi bi-shield-lock text-primary fs-5" />
            </div>

            <div className="p-4">
              {mfaError && <AlertBanner error={mfaError} onDismiss={() => setMfaError(null)} />}

              {mfaStep === 'idle' && (
                <div>
                  <p className="small text-secondary mb-3">
                    Enrolling TOTP adds a second verification step at sign-in and elevates your session assurance level to <code>AAL2</code>.
                  </p>
                  <div className="d-flex flex-wrap gap-2">
                    <button
                      type="button"
                      className="btn btn-primary btn-sm px-3"
                      disabled={mfaBusy}
                      onClick={handleBeginMfa}
                    >
                      <i className="bi bi-qr-code me-1" />
                      {mfaBusy ? 'Generating Secret...' : 'Enroll Authenticator App'}
                    </button>
                    <button
                      type="button"
                      className="btn btn-outline-danger btn-sm"
                      onClick={() => setDisableMfaOpen(true)}
                    >
                      Disable MFA
                    </button>
                  </div>
                </div>
              )}

              {mfaStep === 'enrolling' && mfaData && (
                <form onSubmit={handleConfirmMfa}>
                  <div className="small fw-semibold mb-2">
                    Step 1 — Add secret key to your authenticator app
                  </div>
                  <div className="p-3 bg-light border rounded mb-3">
                    <div className="small text-muted mb-1">Manual Base32 Shared Key</div>
                    <div className="d-flex align-items-center justify-content-between gap-2 mb-2">
                      <code className="fw-bold text-dark fs-6">{mfaData.sharedKey}</code>
                      <CopyIdChip value={mfaData.sharedKey} />
                    </div>
                    <div className="small text-muted mb-1">Provisioning URI</div>
                    <div className="d-flex align-items-center gap-2">
                      <code className="small text-truncate d-block" style={{ maxWidth: 360 }}>
                        {mfaData.authenticatorUri}
                      </code>
                      <CopyIdChip value={mfaData.authenticatorUri} />
                    </div>
                  </div>

                  <div className="mb-3">
                    <label className="form-label small fw-semibold">
                      Step 2 — Enter 6-digit code to confirm
                    </label>
                    <input
                      type="text"
                      inputMode="numeric"
                      className="form-control form-control-sm font-mono"
                      placeholder="123456"
                      maxLength={8}
                      value={totpCode}
                      onChange={(e) => setTotpCode(e.target.value)}
                      required
                    />
                  </div>

                  <div className="d-flex gap-2">
                    <button
                      type="submit"
                      className="btn btn-primary btn-sm px-3"
                      disabled={mfaBusy || totpCode.trim().length < 6}
                    >
                      {mfaBusy ? 'Confirming...' : 'Confirm & Enable MFA'}
                    </button>
                    <button
                      type="button"
                      className="btn btn-light border btn-sm"
                      onClick={() => setMfaStep('idle')}
                    >
                      Cancel
                    </button>
                  </div>
                </form>
              )}

              {mfaStep === 'confirmed' && (
                <div>
                  <div className="alert alert-warning small py-2 mb-3">
                    <i className="bi bi-exclamation-triangle-fill me-2" />
                    <strong>Save these recovery codes now.</strong> They are hashed on the server and will never be displayed again.
                  </div>
                  <div className="row g-2 mb-3">
                    {recoveryCodes.map((code) => (
                      <div key={code} className="col-6">
                        <div className="p-2 bg-light border rounded text-center font-mono small fw-semibold">
                          {code}
                        </div>
                      </div>
                    ))}
                  </div>
                  <div className="d-flex gap-2">
                    <button
                      type="button"
                      className="btn btn-light border btn-sm"
                      onClick={() => {
                        navigator.clipboard?.writeText(recoveryCodes.join('\n'));
                        dispatch(
                          pushToast({
                            variant: 'info',
                            title: 'Recovery codes copied',
                            message: 'Copied all single-use recovery codes to clipboard.',
                          })
                        );
                      }}
                    >
                      <i className="bi bi-copy me-1" /> Copy All Codes
                    </button>
                    <button
                      type="button"
                      className="btn btn-primary btn-sm"
                      onClick={() => setMfaStep('idle')}
                    >
                      Done
                    </button>
                  </div>
                </div>
              )}
            </div>
          </div>
        </div>

        {/* Right: Change Password Card */}
        <div className="col-lg-6">
          <div className="coh-card h-100">
            <div className="coh-card-header">
              <div>
                <span className="fw-semibold small">Change Password</span>
                <div className="small text-muted">
                  Signed in as {currentUser?.email || currentUser?.displayName || 'Current User'}
                </div>
              </div>
              <i className="bi bi-key text-primary fs-5" />
            </div>

            <form onSubmit={handleChangePassword} className="p-4">
              {pwError && <AlertBanner error={pwError} onDismiss={() => setPwError(null)} />}

              <div className="mb-3">
                <label className="form-label small fw-semibold">Current Password</label>
                <input
                  type="password"
                  className="form-control form-control-sm"
                  value={currentPassword}
                  onChange={(e) => setCurrentPassword(e.target.value)}
                  required
                />
              </div>

              <div className="mb-3">
                <label className="form-label small fw-semibold d-flex justify-content-between">
                  <span>New Password</span>
                  <span className="text-muted fw-normal">
                    {pwStrength.passed}/{pwStrength.total} rules
                  </span>
                </label>
                <input
                  type="password"
                  className="form-control form-control-sm font-mono"
                  value={newPassword}
                  onChange={(e) => setNewPassword(e.target.value)}
                  required
                />
                <div className="d-flex flex-wrap gap-2 mt-2">
                  {pwStrength.checks.map((c) => (
                    <span
                      key={c.label}
                      className={`small ${c.ok ? 'text-success' : 'text-muted'}`}
                      style={{ fontSize: '0.74rem' }}
                    >
                      <i className={`bi ${c.ok ? 'bi-check-circle-fill' : 'bi-circle'} me-1`} />
                      {c.label}
                    </span>
                  ))}
                </div>
              </div>

              <button
                type="submit"
                className="btn btn-primary btn-sm px-3"
                disabled={pwBusy || !currentPassword || !pwStrength.valid}
              >
                {pwBusy ? 'Updating Password...' : 'Update Password'}
              </button>
            </form>
          </div>
        </div>
      </div>

      {/* Active Sessions Table */}
      <div className="coh-card">
        <div className="coh-card-header flex-wrap">
          <div>
            <span className="fw-semibold small">
              Active & Historical Sessions ({activeSessionCount} active / {sessions.length} total)
            </span>
            <div className="small text-muted">
              Revoking a session immediately blacklists its JWT <code>sid</code> in Redis and invalidates its rotating refresh token family.
            </div>
          </div>
          <div className="d-flex gap-2">
            <button
              type="button"
              className="btn btn-light border btn-sm"
              onClick={() => dispatch(fetchSessionsThunk())}
              disabled={sessionsLoading}
            >
              <i className="bi bi-arrow-clockwise me-1" /> Refresh
            </button>
            <button
              type="button"
              className="btn btn-outline-danger btn-sm"
              onClick={() => setConfirmSignOutAll(true)}
            >
              <i className="bi bi-box-arrow-right me-1" /> Sign Out All Devices
            </button>
          </div>
        </div>

        {sessionsError && (
          <div className="p-3">
            <AlertBanner error={sessionsError} />
          </div>
        )}

        <div className="table-responsive">
          <table className="table coh-table mb-0">
            <thead>
              <tr>
                <th>Client / Device</th>
                <th>Session ID</th>
                <th>IP Address</th>
                <th>Issued (UTC)</th>
                <th>Expires (UTC)</th>
                <th>Status</th>
                <th className="text-end">Action</th>
              </tr>
            </thead>
            <tbody>
              {sessionsLoading && sessions.length === 0 ? (
                <tr>
                  <td colSpan="7" className="text-center py-4 text-muted small">
                    <span className="spinner-border spinner-border-sm me-2" /> Loading sessions...
                  </td>
                </tr>
              ) : sessions.length === 0 ? (
                <tr>
                  <td colSpan="7" className="text-center py-4 text-muted small">
                    No sessions returned.
                  </td>
                </tr>
              ) : (
                sessions.map((s) => {
                  const sid = s.sessionId || s.id;
                  return (
                    <tr key={sid}>
                      <td>
                        <div className="fw-semibold small">{parseUserAgent(s.userAgent)}</div>
                        <div
                          className="text-muted text-truncate"
                          style={{ maxWidth: 240, fontSize: '0.73rem' }}
                          title={s.userAgent || ''}
                        >
                          {s.userAgent || 'No User-Agent'}
                        </div>
                      </td>
                      <td>
                        <CopyIdChip value={sid} />
                      </td>
                      <td className="font-mono small text-muted">{s.ipAddress || '—'}</td>
                      <td className="small text-muted tabular-nums">{formatUtc(s.issuedAtUtc)}</td>
                      <td className="small text-muted tabular-nums">{formatUtc(s.expiresAtUtc)}</td>
                      <td>
                        <StatusPill status={s.isActive ? 'Active' : 'Revoked'} />
                      </td>
                      <td className="text-end">
                        {s.isActive ? (
                          <button
                            type="button"
                            className="btn btn-outline-danger btn-sm"
                            disabled={revokingId === sid}
                            onClick={() => dispatch(revokeSessionThunk(sid))}
                          >
                            {revokingId === sid ? 'Revoking...' : 'Revoke'}
                          </button>
                        ) : (
                          <span className="small text-muted">
                            {s.revokedAtUtc ? formatUtc(s.revokedAtUtc) : 'Inactive'}
                          </span>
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

      {/* Disable MFA Modal */}
      <AppModal
        open={disableMfaOpen}
        title="Disable Two-Factor Authentication"
        subtitle="Confirm your current password to remove TOTP MFA from your account."
        onClose={() => setDisableMfaOpen(false)}
        size="sm"
      >
        <form onSubmit={handleDisableMfa}>
          <div className="mb-3">
            <label className="form-label small fw-semibold">Current Password</label>
            <input
              type="password"
              className="form-control form-control-sm"
              value={disablePassword}
              onChange={(e) => setDisablePassword(e.target.value)}
              required
            />
          </div>
          <div className="d-flex justify-content-end gap-2">
            <button
              type="button"
              className="btn btn-light border btn-sm"
              onClick={() => setDisableMfaOpen(false)}
            >
              Cancel
            </button>
            <button
              type="submit"
              className="btn btn-danger btn-sm"
              disabled={mfaBusy || !disablePassword}
            >
              {mfaBusy ? 'Disabling...' : 'Disable MFA'}
            </button>
          </div>
        </form>
      </AppModal>

      <ConfirmModal
        open={confirmSignOutAll}
        title="Sign out of all devices?"
        message="This immediately revokes every active session and refresh token family for your account, including this browser."
        confirmLabel="Revoke All & Sign Out"
        confirmVariant="danger"
        onCancel={() => setConfirmSignOutAll(false)}
        onConfirm={() => {
          setConfirmSignOutAll(false);
          dispatch(signOutThunk({ revokeAllSessions: true }));
        }}
      />
    </div>
  );
}
