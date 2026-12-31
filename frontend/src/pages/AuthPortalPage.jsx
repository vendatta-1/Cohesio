import React, { useEffect, useState } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { useDispatch, useSelector } from 'react-redux';
import {
  cancelMfaChallenge,
  clearAuthError,
  setAuthContext,
  setResolvedAcademy,
  setScopeIds,
  setUseCookieTransport,
  signInThunk,
  verifyMfaThunk,
} from '../features/auth/authSlice';
import { IDENTITY_CONTEXTS } from '../constants/iamConstants';
import { iamApi } from '../api/iamApi';
import { lmsApi } from '../api/lmsApi';
import { extractApiError } from '../api/axiosClient';
import AlertBanner from '../components/common/AlertBanner';

export default function AuthPortalPage() {
  const dispatch = useDispatch();
  const [searchParams] = useSearchParams();
  const { context, tenantId, academyId, academyName, useCookieTransport, mfaChallengeId, loading, error } =
    useSelector((state) => state.auth);

  const meta = IDENTITY_CONTEXTS[context];
  const [mode, setMode] = useState('signin'); // 'signin' | 'recovery' | 'verify'
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [showPassword, setShowPassword] = useState(false);
  const [mfaCode, setMfaCode] = useState('');
  const [useRecoveryCode, setUseRecoveryCode] = useState(false);

  // Academy Hostname Discovery
  const [hostnameQuery, setHostnameQuery] = useState('');
  const [resolvingHost, setResolvingHost] = useState(false);
  const [showManualScope, setShowManualScope] = useState(false);

  // Recovery / Verification
  const [recoveryToken, setRecoveryToken] = useState('');
  const [newPassword, setNewPassword] = useState('');
  const [verifyToken, setVerifyToken] = useState('');
  const [localError, setLocalError] = useState(null);
  const [localSuccess, setLocalSuccess] = useState(null);
  const [busy, setBusy] = useState(false);
  const [healthStatus, setHealthStatus] = useState('checking');

  useEffect(() => {
    const paramCtx = (searchParams.get('context') || '').toLowerCase();
    const paramAcademy = searchParams.get('academyId');
    if (['platform', 'tenant', 'academy'].includes(paramCtx)) {
      dispatch(setAuthContext(paramCtx));
    }
    if (paramAcademy) {
      dispatch(setScopeIds({ academyId: paramAcademy }));
    }
  }, [searchParams, dispatch]);

  useEffect(() => {
    iamApi
      .getHealth()
      .then(() => setHealthStatus('online'))
      .catch(() => setHealthStatus('offline'));
  }, []);

  const handleContextSwitch = (next) => {
    dispatch(setAuthContext(next));
    setLocalError(null);
    setLocalSuccess(null);
    setShowManualScope(false);
  };

  const handleResolveAcademy = async () => {
    if (!hostnameQuery.trim()) return;
    setResolvingHost(true);
    setLocalError(null);
    setLocalSuccess(null);
    try {
      const res = await lmsApi.resolveAcademyByHostname(hostnameQuery.trim());
      dispatch(setResolvedAcademy(res.data));
      setLocalSuccess(`Connected to ${res.data.displayName || res.data.name}.`);
    } catch (err) {
      setLocalError(extractApiError(err));
    } finally {
      setResolvingHost(false);
    }
  };

  const handleSignIn = (e) => {
    e.preventDefault();
    setLocalError(null);
    if (context === 'academy' && !academyId.trim()) {
      setLocalError({
        title: 'Academy required',
        detail: 'Resolve your academy by domain or enter an Academy ID before signing in.',
      });
      return;
    }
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
      await iamApi.forgotPassword({ context, academyId: academyId.trim(), email: email.trim() });
      setLocalSuccess(
        'If an account matches this email address, a single-use password reset link has been sent to your inbox.'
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
        academyId: academyId.trim(),
        email: email.trim(),
        token: recoveryToken.trim(),
        newPassword,
      });
      setLocalSuccess('Password reset completed. Sign in with your new password.');
      setMode('signin');
      setPassword(newPassword);
      setRecoveryToken('');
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
      await iamApi.verifyEmail({
        context,
        academyId: academyId.trim(),
        email: email.trim(),
        token: verifyToken.trim(),
      });
      setLocalSuccess('Email verified! You can now sign in.');
      setVerifyToken('');
      setMode('signin');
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
        'If an unconfirmed account exists for this email, a fresh confirmation email has been sent.'
      );
    } catch (err) {
      setLocalError(extractApiError(err));
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="coh-auth-layout">
      {/* Left Brand / SaaS Showcase Pane */}
      <div className="coh-auth-brand-pane">
        <div>
          <div className="d-flex align-items-center gap-3 mb-5">
            <span className="coh-brand-mark" style={{ width: 42, height: 42, fontSize: '1.15rem' }}>
              C
            </span>
            <div>
              <div className="fw-bold text-white fs-5 lh-1 coh-display">Cohesio</div>
              <div className="small mt-1" style={{ color: '#94a3b8' }}>
                SaaS &amp; Admin Governance Console
              </div>
            </div>
          </div>

          <h2 className="h3 fw-bold text-white mb-3 coh-display" style={{ lineHeight: 1.22 }}>
            One unified console for multi-tenant academies, billing, and access governance.
          </h2>
          <p className="small mb-4" style={{ color: '#cbd5e1', lineHeight: 1.7 }}>
            Manage Platform operators, Tenant subscriptions, Academy provisioning, isolated databases,
            and fine-grained RBAC separately from your student &amp; instructor campus portals.
          </p>

          <div className="d-flex flex-column gap-3 small">
            <div className="d-flex gap-3 align-items-start">
              <span
                className="rounded-3 d-inline-flex align-items-center justify-content-center flex-shrink-0"
                style={{ width: 34, height: 34, background: 'rgba(99,102,241,0.2)', color: '#a5b4fc' }}
              >
                <i className="bi bi-shield-lock" />
              </span>
              <div>
                <div className="text-white fw-semibold">Three Isolated Identity Planes</div>
                <div style={{ color: '#94a3b8' }}>
                  Platform, Tenant, and Academy sessions with rotating HttpOnly cookies and Redis instant revocation.
                </div>
              </div>
            </div>

            <div className="d-flex gap-3 align-items-start">
              <span
                className="rounded-3 d-inline-flex align-items-center justify-content-center flex-shrink-0"
                style={{ width: 34, height: 34, background: 'rgba(13,148,136,0.22)', color: '#5eead4' }}
              >
                <i className="bi bi-building-check" />
              </span>
              <div>
                <div className="text-white fw-semibold">Zero-Leak White-Label Delivery</div>
                <div style={{ color: '#94a3b8' }}>
                  Students and instructors use branded academy campuses without seeing SaaS or IAM controls.
                </div>
              </div>
            </div>
          </div>

          <div className="mt-5">
            <Link
              to="/explore"
              className="btn btn-outline-light btn-sm px-3 d-inline-flex align-items-center gap-2"
            >
              <i className="bi bi-compass" />
              <span>Explore Public Academy Catalogs</span>
            </Link>
          </div>
        </div>

        <div
          className="pt-3 border-top small d-flex align-items-center justify-content-between"
          style={{ borderColor: 'rgba(148,163,184,0.2)', color: '#94a3b8' }}
        >
          <span>Cohesio Cloud Platform</span>
          <span className="d-inline-flex align-items-center gap-2">
            <span className={`coh-pulse-dot ${healthStatus}`} />
            <span>
              {healthStatus === 'online'
                ? 'System Operational'
                : healthStatus === 'offline'
                  ? 'API Offline'
                  : 'Checking...'}
            </span>
          </span>
        </div>
      </div>

      {/* Right Authentication Form Pane */}
      <div className="coh-auth-form-pane">
        <div className="w-100 coh-page-enter" style={{ maxWidth: 460 }}>
          <div className="d-flex d-lg-none align-items-center justify-content-between mb-3">
            <div className="d-flex align-items-center gap-2">
              <span className="coh-brand-mark">C</span>
              <span className="fw-bold coh-display fs-5">Cohesio</span>
            </div>
            <Link to="/explore" className="btn btn-light border btn-sm">
              Explore Catalogs
            </Link>
          </div>

          <div className="coh-card p-4 shadow-sm">
            <div className="mb-3">
              <div
                className="small fw-semibold text-uppercase text-primary mb-1"
                style={{ letterSpacing: '0.06em', fontSize: '0.7rem' }}
              >
                SaaS &amp; Admin Console
              </div>
              <h5 className="fw-bold mb-1">Administrator Sign In</h5>
              <p className="small text-muted mb-0">{meta.tagline}</p>
            </div>

            {/* Identity Plane Segmented Selector */}
            <div className="coh-segmented w-100 d-flex mb-3">
              {Object.values(IDENTITY_CONTEXTS).map((ctx) => (
                <button
                  key={ctx.key}
                  type="button"
                  className={`flex-fill ${context === ctx.key ? 'active' : ''}`}
                  onClick={() => handleContextSwitch(ctx.key)}
                >
                  {ctx.shortLabel}
                </button>
              ))}
            </div>

            {/* Sub-flow tabs (Admin Console only — student sign-up lives on white-label campus) */}
            {!mfaChallengeId && (
              <ul className="nav nav-tabs nav-fill small mb-3">
                <li className="nav-item">
                  <button
                    type="button"
                    className={`nav-link py-1 ${mode === 'signin' ? 'active fw-semibold' : 'text-secondary'}`}
                    onClick={() => { setMode('signin'); setLocalError(null); setLocalSuccess(null); }}
                  >
                    Sign In
                  </button>
                </li>
                <li className="nav-item">
                  <button
                    type="button"
                    className={`nav-link py-1 ${mode === 'recovery' ? 'active fw-semibold' : 'text-secondary'}`}
                    onClick={() => { setMode('recovery'); setLocalError(null); setLocalSuccess(null); }}
                  >
                    Reset
                  </button>
                </li>
                <li className="nav-item">
                  <button
                    type="button"
                    className={`nav-link py-1 ${mode === 'verify' ? 'active fw-semibold' : 'text-secondary'}`}
                    onClick={() => { setMode('verify'); setLocalError(null); setLocalSuccess(null); }}
                  >
                    Verify Email
                  </button>
                </li>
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

            {context === 'academy' && !mfaChallengeId && (
              <div className="mb-3 p-3 rounded-3 border bg-light">
                <div className="d-flex align-items-center justify-content-between mb-1">
                  <label className="form-label small fw-semibold mb-0">Find Academy by Domain</label>
                  <button
                    type="button"
                    className="btn btn-link btn-sm p-0 text-decoration-none"
                    style={{ fontSize: '0.75rem' }}
                    onClick={() => setShowManualScope((v) => !v)}
                  >
                    {showManualScope ? 'Hide ID input' : 'Enter ID directly'}
                  </button>
                </div>

                <div className="input-group input-group-sm">
                  <input
                    type="text"
                    className="form-control"
                    placeholder="e.g. academy.yourdomain.com"
                    value={hostnameQuery}
                    onChange={(e) => setHostnameQuery(e.target.value)}
                    onKeyDown={(e) => {
                      if (e.key === 'Enter') {
                        e.preventDefault();
                        handleResolveAcademy();
                      }
                    }}
                  />
                  <button
                    type="button"
                    className="btn btn-outline-primary"
                    onClick={handleResolveAcademy}
                    disabled={resolvingHost || !hostnameQuery.trim()}
                  >
                    {resolvingHost ? 'Finding...' : 'Resolve'}
                  </button>
                </div>

                {academyId && (
                  <div className="d-flex align-items-center gap-2 mt-2 small text-success">
                    <i className="bi bi-patch-check-fill" />
                    <span className="fw-medium text-truncate">
                      {academyName || `Academy ${academyId.slice(0, 8)}`}
                    </span>
                  </div>
                )}

                {showManualScope && (
                  <div className="mt-2">
                    <input
                      type="text"
                      className="form-control form-control-sm font-mono"
                      placeholder="Academy GUID"
                      value={academyId}
                      onChange={(e) => dispatch(setScopeIds({ academyId: e.target.value, academyName: '' }))}
                    />
                  </div>
                )}
              </div>
            )}

            {mfaChallengeId ? (
              <form onSubmit={handleMfaVerify}>
                <div className="mb-3">
                  <h6 className="fw-bold mb-1">Two-Factor Authentication Required</h6>
                  <p className="small text-muted mb-0">
                    Enter the 6-digit code from your authenticator app or a backup recovery code.
                  </p>
                </div>
                <div className="mb-3">
                  <label className="form-label small fw-semibold">
                    {useRecoveryCode ? 'Recovery Code' : '6-Digit TOTP Code'}
                  </label>
                  <input
                    type="text"
                    className="form-control font-mono"
                    placeholder={useRecoveryCode ? 'XXXX-XXXX' : '000000'}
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
                    Use a single-use recovery code instead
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
                    {loading ? 'Verifying...' : 'Verify & Sign In'}
                  </button>
                </div>
              </form>
            ) : mode === 'signin' ? (
              <form onSubmit={handleSignIn}>
                {context === 'tenant' && (
                  <div className="mb-2">
                    <button
                      type="button"
                      className="btn btn-link btn-sm p-0 text-decoration-none text-muted"
                      style={{ fontSize: '0.78rem' }}
                      onClick={() => setShowManualScope((v) => !v)}
                    >
                      <i className={`bi bi-chevron-${showManualScope ? 'down' : 'right'} me-1`} />
                      Specify Organization / Tenant ID (optional)
                    </button>
                    {showManualScope && (
                      <input
                        type="text"
                        className="form-control form-control-sm font-mono mt-1"
                        placeholder="Leave blank to use your active organization"
                        value={tenantId}
                        onChange={(e) => dispatch(setScopeIds({ tenantId: e.target.value }))}
                      />
                    )}
                  </div>
                )}

                <div className="mb-3">
                  <label className="form-label small fw-semibold">Email Address</label>
                  <input
                    type="email"
                    className="form-control"
                    placeholder="name@organization.com"
                    value={email}
                    onChange={(e) => setEmail(e.target.value)}
                    autoComplete="email"
                    required
                  />
                </div>

                <div className="mb-3">
                  <label className="form-label small fw-semibold">Password</label>
                  <div className="input-group">
                    <input
                      type={showPassword ? 'text' : 'password'}
                      className="form-control"
                      placeholder="Enter your password"
                      value={password}
                      onChange={(e) => setPassword(e.target.value)}
                      autoComplete="current-password"
                      required
                    />
                    <button
                      type="button"
                      className="btn btn-outline-secondary"
                      onClick={() => setShowPassword((v) => !v)}
                      title={showPassword ? 'Hide password' : 'Show password'}
                    >
                      <i className={`bi ${showPassword ? 'bi-eye-slash' : 'bi-eye'}`} />
                    </button>
                  </div>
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
                    Secure HttpOnly refresh cookie session
                  </label>
                </div>

                <button type="submit" className="btn btn-primary w-100 py-2" disabled={loading}>
                  {loading ? (
                    <>
                      <span className="spinner-border spinner-border-sm me-2" />
                      Signing in...
                    </>
                  ) : (
                    `Sign in to ${meta.shortLabel} Console`
                  )}
                </button>
              </form>
            ) : mode === 'recovery' ? (
              <div>
                <form onSubmit={handleForgot} className="mb-3 pb-3 border-bottom">
                  <div className="small fw-semibold mb-2">Step 1 — Request Reset Link</div>
                  <div className="input-group input-group-sm">
                    <input
                      type="email"
                      className="form-control"
                      placeholder="Account email address"
                      value={email}
                      onChange={(e) => setEmail(e.target.value)}
                      required
                    />
                    <button type="submit" className="btn btn-outline-primary" disabled={busy}>
                      Send Link
                    </button>
                  </div>
                </form>

                <form onSubmit={handleReset}>
                  <div className="small fw-semibold mb-2">Step 2 — Complete Password Reset</div>
                  <div className="mb-2">
                    <input
                      type="text"
                      className="form-control form-control-sm font-mono"
                      placeholder="Reset token from email"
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
                    {busy ? 'Resetting...' : 'Reset Password'}
                  </button>
                </form>
              </div>
            ) : (
              <form onSubmit={handleVerifyEmail}>
                <p className="small text-muted mb-3">
                  Enter your email and the single-use verification token sent to your inbox.
                </p>
                <div className="mb-2">
                  <label className="form-label small fw-semibold">Email Address</label>
                  <input
                    type="email"
                    className="form-control form-control-sm"
                    placeholder="name@organization.com"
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
                  <button type="submit" className="btn btn-primary btn-sm py-2" disabled={busy}>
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
            )}
          </div>

          <div className="text-center mt-3 small text-muted">
            Student or instructor?{' '}
            <Link to="/explore" className="text-decoration-none fw-semibold">
              Open your Academy Portal <i className="bi bi-arrow-right" />
            </Link>
          </div>
        </div>
      </div>
    </div>
  );
}
