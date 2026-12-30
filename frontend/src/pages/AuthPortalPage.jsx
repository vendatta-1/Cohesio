import React, { useEffect, useState } from 'react';
import { useDispatch, useSelector } from 'react-redux';
import {
  cancelMfaChallenge,
  clearAuthError,
  setAuthContext,
  setScopeIds,
  setUseCookieTransport,
  signInThunk,
  verifyMfaThunk,
} from '../features/auth/authSlice';
import { API_BASE_URL, IDENTITY_CONTEXTS } from '../constants/iamConstants';
import { iamApi } from '../api/iamApi';
import { extractApiError } from '../api/axiosClient';
import { evaluatePasswordStrength } from '../utils/formatters';
import AlertBanner from '../components/common/AlertBanner';

export default function AuthPortalPage() {
  const dispatch = useDispatch();
  const { context, tenantId, academyId, useCookieTransport, mfaChallengeId, loading, error } =
    useSelector((state) => state.auth);

  const meta = IDENTITY_CONTEXTS[context];
  const [mode, setMode] = useState('signin'); // 'signin' | 'recovery' | 'register'
  const [email, setEmail] = useState(meta.devEmail);
  const [password, setPassword] = useState(meta.devPassword);
  const [mfaCode, setMfaCode] = useState('');
  const [useRecoveryCode, setUseRecoveryCode] = useState(false);

  // Recovery / Registration states
  const [recoveryToken, setRecoveryToken] = useState('');
  const [newPassword, setNewPassword] = useState('');
  const [regDisplayName, setRegDisplayName] = useState('');
  const [regEmail, setRegEmail] = useState('');
  const [regPassword, setRegPassword] = useState('');
  const [verifyToken, setVerifyToken] = useState('');
  const [localError, setLocalError] = useState(null);
  const [localSuccess, setLocalSuccess] = useState(null);
  const [busy, setBusy] = useState(false);
  const [healthStatus, setHealthStatus] = useState('checking');

  useEffect(() => {
    iamApi
      .getHealth()
      .then(() => setHealthStatus('online'))
      .catch(() => setHealthStatus('offline'));
  }, []);

  const handleContextSwitch = (next) => {
    const nextMeta = IDENTITY_CONTEXTS[next];
    dispatch(setAuthContext(next));
    setEmail(nextMeta.devEmail);
    setPassword(nextMeta.devPassword);
    setLocalError(null);
    setLocalSuccess(null);
    if (next !== 'academy' && mode === 'register') setMode('signin');
  };

  const handleSignIn = (e) => {
    e.preventDefault();
    setLocalError(null);
    dispatch(
      signInThunk({
        context,
        email: email.trim(),
        password,
        tenantId: tenantId.trim(),
        academyId: academyId.trim(),
        useCookie: useCookieTransport,
      })
    );
  };

  const handleMfaVerify = (e) => {
    e.preventDefault();
    dispatch(verifyMfaThunk({ code: mfaCode.trim(), useRecoveryCode }));
  };

  const handleForgot = async (e) => {
    e.preventDefault();
    setBusy(true);
    setLocalError(null);
    setLocalSuccess(null);
    try {
      await iamApi.forgotPassword({ context, academyId, email: email.trim() });
      setLocalSuccess(
        'If an account exists for this email, a reset token was queued via Outbox. Inspect Mailpit at http://localhost:8025.'
      );
    } catch (err) {
      setLocalError(extractApiError(err));
    } finally {
      setBusy(false);
    }
  };

  const handleReset = async (e) => {
    e.preventDefault();
    setBusy(true);
    setLocalError(null);
    setLocalSuccess(null);
    try {
      await iamApi.resetPassword({
        context,
        academyId,
        email: email.trim(),
        token: recoveryToken.trim(),
        newPassword,
      });
      setLocalSuccess('Password reset completed. All prior sessions were revoked — sign in with your new password.');
      setMode('signin');
      setPassword(newPassword);
    } catch (err) {
      setLocalError(extractApiError(err));
    } finally {
      setBusy(false);
    }
  };

  const handleRegisterStudent = async (e) => {
    e.preventDefault();
    setBusy(true);
    setLocalError(null);
    setLocalSuccess(null);
    try {
      await iamApi.registerAcademyStudent({
        academyId: academyId.trim(),
        email: regEmail.trim(),
        password: regPassword,
        displayName: regDisplayName.trim(),
      });
      setLocalSuccess(
        'Student account created! Check Mailpit (http://localhost:8025) for the verification token and confirm below.'
      );
    } catch (err) {
      setLocalError(extractApiError(err));
    } finally {
      setBusy(false);
    }
  };

  const handleVerifyEmail = async (e) => {
    e.preventDefault();
    setBusy(true);
    setLocalError(null);
    setLocalSuccess(null);
    try {
      const targetEmail = mode === 'register' ? regEmail.trim() : email.trim();
      await iamApi.verifyEmail({
        context,
        academyId: academyId.trim(),
        email: targetEmail,
        token: verifyToken.trim(),
      });
      setLocalSuccess('Email verified and account activated! You can now sign in.');
      setMode('signin');
      setEmail(targetEmail);
      if (regPassword) setPassword(regPassword);
    } catch (err) {
      setLocalError(extractApiError(err));
    } finally {
      setBusy(false);
    }
  };

  const handleResendVerification = async () => {
    if (!email.trim()) return;
    setBusy(true);
    setLocalError(null);
    setLocalSuccess(null);
    try {
      await iamApi.resendEmailVerification({
        context,
        academyId: academyId.trim(),
        email: email.trim(),
      });
      setLocalSuccess(
        'If an unconfirmed account exists for this email, a fresh confirmation email was queued. Check Mailpit at http://localhost:8025.'
      );
    } catch (err) {
      setLocalError(extractApiError(err));
    } finally {
      setBusy(false);
    }
  };

  const regStrength = evaluatePasswordStrength(regPassword, 'academy');

  return (
    <div className="coh-auth-layout">
      <div className="coh-auth-brand-pane">
        <div>
          <div className="d-flex align-items-center gap-2 mb-4">
            <span
              className="d-inline-flex align-items-center justify-content-center rounded-2 text-white fw-bold"
              style={{ width: 36, height: 36, background: 'var(--coh-accent)' }}
            >
              C
            </span>
            <div>
              <div className="fw-bold text-white fs-5 lh-1">Cohesio</div>
              <div className="small" style={{ color: '#94a3b8' }}>
                Identity &amp; Access Management
              </div>
            </div>
          </div>

          <h2 className="h4 fw-bold text-white mb-3">
            Three strictly isolated identity planes. One governance console.
          </h2>
          <p className="small" style={{ color: '#94a3b8', lineHeight: 1.65 }}>
            Manage Platform Operators, Tenant Administrators, and Academy-local Accounts with
            context-bound JWT signing, instant Redis session revocation, granular RBAC matrices,
            time-bounded delegations, and live fail-closed policy simulation.
          </p>

          <div className="mt-4 d-flex flex-column gap-3 small">
            <div className="d-flex gap-2">
              <i className="bi bi-shield-lock text-indigo" style={{ color: '#818cf8' }} />
              <div>
                <div className="text-white fw-medium">XSS-Safe Token Architecture</div>
                <div style={{ color: '#94a3b8' }}>
                  Short-lived JWT in Redux memory; rotating refresh token in <code>HttpOnly; SameSite=Strict</code> cookie.
                </div>
              </div>
            </div>
            <div className="d-flex gap-2">
              <i className="bi bi-lightning-charge" style={{ color: '#34d399' }} />
              <div>
                <div className="text-white fw-medium">Instant Revocation &amp; Replay Defense</div>
                <div style={{ color: '#94a3b8' }}>
                  Suspensions, logouts, and password resets invalidate active tokens immediately via Redis.
                </div>
              </div>
            </div>
          </div>
        </div>

        <div className="pt-3 border-top small" style={{ borderColor: 'var(--coh-rail-border)', color: '#94a3b8' }}>
          <div className="d-flex align-items-center justify-content-between">
            <span className="font-mono">{API_BASE_URL}</span>
            <span className="d-inline-flex align-items-center gap-1">
              <span
                className="coh-status-dot"
                style={{
                  background:
                    healthStatus === 'online'
                      ? '#10b981'
                      : healthStatus === 'offline'
                        ? '#ef4444'
                        : '#f59e0b',
                }}
              />
              <span>
                {healthStatus === 'online'
                  ? 'API Healthy'
                  : healthStatus === 'offline'
                    ? 'API Unreachable'
                    : 'Checking...'}
              </span>
            </span>
          </div>
        </div>
      </div>

      <div className="coh-auth-form-pane">
        <div className="w-100" style={{ maxWidth: 440 }}>
          <div className="coh-card p-4">
            {/* Identity Plane Selector */}
            <label className="form-label small fw-semibold text-muted text-uppercase mb-2" style={{ fontSize: '0.7rem' }}>
              Identity Plane
            </label>
            <div className="btn-group w-100 mb-3" role="group">
              {Object.values(IDENTITY_CONTEXTS).map((ctx) => (
                <button
                  key={ctx.key}
                  type="button"
                  className={`btn btn-sm ${
                    context === ctx.key ? 'btn-primary' : 'btn-outline-secondary'
                  }`}
                  onClick={() => handleContextSwitch(ctx.key)}
                >
                  {ctx.label.replace(' IAM', '')}
                </button>
              ))}
            </div>

            {/* Sub-flow tabs */}
            {!mfaChallengeId && (
              <ul className="nav nav-tabs nav-fill small mb-3">
                <li className="nav-item">
                  <button
                    type="button"
                    className={`nav-link py-1 ${mode === 'signin' ? 'active fw-semibold' : 'text-secondary'}`}
                    onClick={() => {
                      setMode('signin');
                      setLocalError(null);
                      setLocalSuccess(null);
                    }}
                  >
                    Sign In
                  </button>
                </li>
                <li className="nav-item">
                  <button
                    type="button"
                    className={`nav-link py-1 ${mode === 'recovery' ? 'active fw-semibold' : 'text-secondary'}`}
                    onClick={() => {
                      setMode('recovery');
                      setLocalError(null);
                      setLocalSuccess(null);
                    }}
                  >
                    Reset Password
                  </button>
                </li>
                <li className="nav-item">
                  <button
                    type="button"
                    className={`nav-link py-1 ${mode === 'verify' ? 'active fw-semibold' : 'text-secondary'}`}
                    onClick={() => {
                      setMode('verify');
                      setLocalError(null);
                      setLocalSuccess(null);
                    }}
                  >
                    Verify Email
                  </button>
                </li>
                {context === 'academy' && (
                  <li className="nav-item">
                    <button
                      type="button"
                      className={`nav-link py-1 ${mode === 'register' ? 'active fw-semibold' : 'text-secondary'}`}
                      onClick={() => {
                        setMode('register');
                        setLocalError(null);
                        setLocalSuccess(null);
                      }}
                    >
                      Register
                    </button>
                  </li>
                )}
              </ul>
            )}

            <AlertBanner
              error={error || localError}
              success={localSuccess}
              onDismiss={() => {
                dispatch(clearAuthError());
                setLocalError(null);
                setLocalSuccess(null);
              }}
            />

            {/* MFA Step */}
            {mfaChallengeId ? (
              <form onSubmit={handleMfaVerify}>
                <div className="mb-3">
                  <h6 className="fw-bold mb-1">Two-Factor Authentication Required</h6>
                  <p className="small text-muted mb-0">
                    Enter the 6-digit code from your authenticator app or use a one-time recovery code.
                  </p>
                </div>

                <div className="mb-3">
                  <label className="form-label small fw-semibold">
                    {useRecoveryCode ? 'Recovery Code' : '6-Digit TOTP Code'}
                  </label>
                  <input
                    type="text"
                    className="form-control font-mono"
                    placeholder={useRecoveryCode ? 'XXXX-XXXX' : '123456'}
                    value={mfaCode}
                    onChange={(e) => setMfaCode(e.target.value)}
                    required
                    autoFocus
                  />
                </div>

                <div className="form-check mb-3">
                  <input
                    id="useRecoveryCheck"
                    type="checkbox"
                    className="form-check-input"
                    checked={useRecoveryCode}
                    onChange={(e) => setUseRecoveryCode(e.target.checked)}
                  />
                  <label className="form-check-label small" htmlFor="useRecoveryCheck">
                    Use a backup recovery code instead
                  </label>
                </div>

                <div className="d-flex gap-2">
                  <button
                    type="button"
                    className="btn btn-light border btn-sm"
                    onClick={() => dispatch(cancelMfaChallenge())}
                  >
                    Back
                  </button>
                  <button type="submit" className="btn btn-primary btn-sm flex-grow-1" disabled={loading}>
                    {loading ? 'Verifying...' : 'Verify & Complete Sign In'}
                  </button>
                </div>
              </form>
            ) : mode === 'signin' ? (
              <form onSubmit={handleSignIn}>
                {context === 'tenant' && (
                  <div className="mb-3">
                    <label className="form-label small fw-semibold">Tenant ID</label>
                    <input
                      type="text"
                      className="form-control form-control-sm font-mono"
                      value={tenantId}
                      onChange={(e) => dispatch(setScopeIds({ tenantId: e.target.value }))}
                      required
                    />
                  </div>
                )}

                <li className="nav-item">
                  <button
                    type="button"
                    className={`nav-link py-1 ${mode === 'verify' ? 'active fw-semibold' : 'text-secondary'}`}
                    onClick={() => {
                      setMode('verify');
                      setLocalError(null);
                      setLocalSuccess(null);
                    }}
                  >
                    Verify Email
                  </button>
                </li>
                {context === 'academy' && (
                  <div className="mb-3">
                    <label className="form-label small fw-semibold">Academy ID</label>
                    <input
                      type="text"
                      className="form-control form-control-sm font-mono"
                      value={academyId}
                      onChange={(e) => dispatch(setScopeIds({ academyId: e.target.value }))}
                      required
                    />
                  </div>
                )}

                <div className="mb-3">
                  <label className="form-label small fw-semibold">Email / Identifier</label>
                  <input
                    type="email"
                    className="form-control"
                    value={email}
                    onChange={(e) => setEmail(e.target.value)}
                    required
                  />
                </div>

                <div className="mb-3">
                  <label className="form-label small fw-semibold">Password</label>
                  <input
                    type="password"
                    className="form-control"
                    value={password}
                    onChange={(e) => setPassword(e.target.value)}
                    required
                  />
                </div>

                <div className="form-check form-switch mb-3">
                  <input
                    id="cookieSwitch"
                    type="checkbox"
                    className="form-check-input"
                    checked={useCookieTransport}
                    onChange={(e) => dispatch(setUseCookieTransport(e.target.checked))}
                  />
                  <label className="form-check-label small text-secondary" htmlFor="cookieSwitch">
                    HttpOnly cookie refresh transport (<code>X-Auth-Transport: cookie</code>)
                  </label>
                </div>

                <button type="submit" className="btn btn-primary w-100 fw-medium" disabled={loading}>
                  {loading ? 'Authenticating...' : `Sign in to ${meta.label}`}
                </button>
              </form>
            ) : mode === 'recovery' ? (
              <div>
                <form onSubmit={handleForgot} className="mb-3 pb-3 border-bottom">
                  <div className="small fw-semibold mb-2">Step 1 — Request Reset Token</div>
                  <div className="input-group input-group-sm">
                    <input
                      type="email"
                      className="form-control"
                      placeholder="Account email"
                      value={email}
                      onChange={(e) => setEmail(e.target.value)}
                      required
                    />
                    <button type="submit" className="btn btn-outline-primary" disabled={busy}>
                      Send Reset
                    </button>
                  </div>
                </form>

                <form onSubmit={handleReset}>
                  <div className="small fw-semibold mb-2">Step 2 — Complete Reset (Token from Mailpit)</div>
                  <div className="mb-2">
                    <input
                      type="text"
                      className="form-control form-control-sm font-mono"
                      placeholder="Paste reset token"
                      value={recoveryToken}
                      onChange={(e) => setRecoveryToken(e.target.value)}
                      required
                    />
                  </div>
                  <div className="mb-3">
                    <input
                      type="password"
                      className="form-control form-control-sm"
                      placeholder="New password"
                      value={newPassword}
                      onChange={(e) => setNewPassword(e.target.value)}
                      required
                    />
                  </div>
                  <button type="submit" className="btn btn-primary btn-sm w-100" disabled={busy}>
                    Reset Password
                  </button>
                </form>
              </div>
            ) : mode === 'verify' ? (
              <div>
                <p className="small text-muted mb-3">
                  Confirm your account email with the single-use token from{' '}
                  <a href="http://localhost:8025" target="_blank" rel="noreferrer">
                    Mailpit (localhost:8025)
                  </a>
                  .
                </p>
                <form onSubmit={handleVerifyEmail}>
                  <div className="mb-2">
                    <label className="form-label small fw-semibold">Email Address</label>
                    <input
                      type="email"
                      className="form-control form-control-sm"
                      value={email}
                      onChange={(e) => setEmail(e.target.value)}
                      required
                    />
                  </div>
                  <div className="mb-3">
                    <label className="form-label small fw-semibold">Verification Token</label>
                    <textarea
                      rows="2"
                      className="form-control form-control-sm font-mono"
                      placeholder="Paste verification token"
                      value={verifyToken}
                      onChange={(e) => setVerifyToken(e.target.value)}
                      required
                    />
                  </div>
                  <div className="d-grid gap-2">
                    <button type="submit" className="btn btn-primary btn-sm" disabled={busy}>
                      {busy ? 'Verifying...' : 'Confirm Email & Activate'}
                    </button>
                    <button
                      type="button"
                      className="btn btn-light border btn-sm"
                      disabled={busy || !email.trim()}
                      onClick={handleResendVerification}
                    >
                      Resend Verification Email
                    </button>
                  </div>
                </form>
              </div>
            ) : (
              <div>
                <form onSubmit={handleRegisterStudent} className="mb-3 pb-3 border-bottom">
                  <div className="small fw-semibold mb-2">Step 1 — Academy Self-Registration</div>
                  <div className="mb-2">
                    <input
                      type="text"
                      className="form-control form-control-sm"
                      placeholder="Full Name"
                      value={regDisplayName}
                      onChange={(e) => setRegDisplayName(e.target.value)}
                      required
                    />
                  </div>
                  <div className="mb-2">
                    <input
                      type="email"
                      className="form-control form-control-sm"
                      placeholder="Email address"
                      value={regEmail}
                      onChange={(e) => setRegEmail(e.target.value)}
                      required
                    />
                  </div>
                  <div className="mb-2">
                    <input
                      type="password"
                      className="form-control form-control-sm"
                      placeholder="Password (min 8 chars, upper, lower, digit)"
                      value={regPassword}
                      onChange={(e) => setRegPassword(e.target.value)}
                      required
                    />
                    {regPassword && (
                      <div className="progress mt-1" style={{ height: 4 }}>
                        <div
                          className={`progress-bar ${regStrength.valid ? 'bg-success' : 'bg-warning'}`}
                          style={{ width: `${regStrength.pct}%` }}
                        />
                      </div>
                    )}
                  </div>
                  <button type="submit" className="btn btn-primary btn-sm w-100" disabled={busy}>
                    Create Student Account
                  </button>
                </form>

                <form onSubmit={handleVerifyEmail}>
                  <div className="small fw-semibold mb-2">Step 2 — Verify Email Token (from Mailpit)</div>
                  <div className="input-group input-group-sm">
                    <input
                      type="text"
                      className="form-control font-mono"
                      placeholder="Verification token"
                      value={verifyToken}
                      onChange={(e) => setVerifyToken(e.target.value)}
                      required
                    />
                    <button type="submit" className="btn btn-success" disabled={busy}>
                      Verify
                    </button>
                  </div>
                </form>
              </div>
            )}
          </div>

          <div className="text-center small text-muted mt-3">
            Local dev seed credentials are pre-populated when switching identity planes.
          </div>
        </div>
      </div>
    </div>
  );
}
