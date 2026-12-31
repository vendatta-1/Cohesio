import React, { useEffect, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { useDispatch, useSelector } from 'react-redux';
import {
  cancelMfaChallenge,
  clearAuthError,
  setResolvedAcademy,
  setScopeIds,
  signInThunk,
  verifyMfaThunk,
} from '../features/auth/authSlice';
import { iamApi } from '../api/iamApi';
import { lmsApi } from '../api/lmsApi';
import { extractApiError } from '../api/axiosClient';
import { evaluatePasswordStrength } from '../utils/formatters';
import { getAcademyInitials } from '../utils/portalAccess';
import AlertBanner from '../components/common/AlertBanner';

export default function AcademyAuthPage({ initialMode = 'signin' }) {
  const { academyId } = useParams();
  const dispatch = useDispatch();
  const navigate = useNavigate();

  const { mfaChallengeId, loading, error, academyName } = useSelector((state) => state.auth);

  const [mode, setMode] = useState(initialMode); // 'signin' | 'register' | 'recovery' | 'verify'
  const [branding, setBranding] = useState(null);
  const [brandingError, setBrandingError] = useState(null);

  // Sign-In state
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [showPassword, setShowPassword] = useState(false);
  const [mfaCode, setMfaCode] = useState('');
  const [useRecoveryCode, setUseRecoveryCode] = useState(false);

  // Student registration state
  const [regName, setRegName] = useState('');
  const [regEmail, setRegEmail] = useState('');
  const [regPassword, setRegPassword] = useState('');

  // Recovery / Verify state
  const [recoveryToken, setRecoveryToken] = useState('');
  const [newPassword, setNewPassword] = useState('');
  const [verifyToken, setVerifyToken] = useState('');

  const [busy, setBusy] = useState(false);
  const [localError, setLocalError] = useState(null);
  const [localSuccess, setLocalSuccess] = useState(null);

  useEffect(() => {
    setMode(initialMode);
    setLocalError(null);
    setLocalSuccess(null);
    dispatch(clearAuthError());
  }, [initialMode, dispatch]);

  useEffect(() => {
    if (!academyId) return;
    let active = true;
    dispatch(setScopeIds({ academyId }));

    lmsApi
      .getPublicAcademyProfile(academyId)
      .then((res) => {
        if (!active) return;
        setBranding(res.data);
        setBrandingError(null);
        dispatch(setResolvedAcademy(res.data));
      })
      .catch((err) => {
        if (!active) return;
        setBrandingError(extractApiError(err));
      });

    return () => {
      active = false;
    };
  }, [academyId, dispatch]);

  const displayName = branding?.displayName || branding?.name || academyName || 'Academy Portal';
  const initials = getAcademyInitials(displayName);
  const regStrength = evaluatePasswordStrength(regPassword, 'academy');

  const activeError = error || localError;
  const showResendButton =
    activeError?.code === 'Auth.EmailNotVerified' ||
    String(activeError?.detail || '').toLowerCase().includes('confirm') ||
    String(activeError?.title || '').toLowerCase().includes('verif');

  const handleSignIn = async (e) => {
    e.preventDefault();
    setLocalError(null);
    setLocalSuccess(null);
    const result = await dispatch(
      signInThunk({
        context: 'academy',
        email: email.trim(),
        password,
        academyId,
        useCookie: true,
      })
    );
    if (signInThunk.fulfilled.match(result) && !result.payload.mfaRequired) {
      navigate('/learning', { replace: true });
    }
  };

  const handleMfaVerify = async (e) => {
    e.preventDefault();
    const result = await dispatch(verifyMfaThunk({ code: mfaCode.trim(), useRecoveryCode }));
    if (verifyMfaThunk.fulfilled.match(result)) {
      navigate('/learning', { replace: true });
    }
  };

  const handleRegisterStudent = async (e) => {
    e.preventDefault();
    setBusy(true);
    setLocalError(null);
    setLocalSuccess(null);
    try {
      await iamApi.registerAcademyStudent({
        academyId,
        displayName: regName.trim(),
        email: regEmail.trim(),
        password: regPassword,
      });
      setLocalSuccess(
        'Your student account has been created. Please check your email inbox to confirm your address before signing in.'
      );
      setEmail(regEmail.trim());
      setRegName('');
      setRegEmail('');
      setRegPassword('');
      setMode('verify');
    } catch (err) {
      setLocalError(extractApiError(err));
    } finally {
      setBusy(false);
    }
  };

  const handleForgot = async (e) => {
    e.preventDefault();
    setBusy(true);
    setLocalError(null);
    setLocalSuccess(null);
    try {
      await iamApi.forgotPassword({ context: 'academy', academyId, email: email.trim() });
      setLocalSuccess(
        'If an account matches this email address, a password reset link has been sent to your inbox.'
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
        context: 'academy',
        academyId,
        email: email.trim(),
        token: recoveryToken.trim(),
        newPassword,
      });
      setLocalSuccess('Your password has been updated. You can now sign in.');
      setRecoveryToken('');
      setPassword(newPassword);
      setNewPassword('');
      setMode('signin');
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
        context: 'academy',
        academyId,
        email: email.trim(),
        token: verifyToken.trim(),
      });
      setLocalSuccess('Email confirmed! Your account is active — sign in to start learning.');
      setVerifyToken('');
      setMode('signin');
    } catch (err) {
      setLocalError(extractApiError(err));
    } finally {
      setBusy(false);
    }
  };

  const handleResend = async () => {
    if (!email.trim()) return;
    setBusy(true);
    setLocalError(null);
    setLocalSuccess(null);
    try {
      await iamApi.resendEmailVerification({ context: 'academy', academyId, email: email.trim() });
      setLocalSuccess(
        'If an unconfirmed account exists for this email, a fresh confirmation link has been sent.'
      );
    } catch (err) {
      setLocalError(extractApiError(err));
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="coh-auth-layout">
      {/* Left Academy Branded Showcase Pane */}
      <div
        className="coh-auth-brand-pane"
        style={{
          background: 'linear-gradient(155deg, #0f172a 0%, #134e4a 58%, #0f766e 100%)',
        }}
      >
        <div>
          <Link
            to={`/academy/${academyId}/catalog`}
            className="d-inline-flex align-items-center gap-3 mb-5 text-decoration-none"
          >
            <span
              className="rounded-3 d-inline-flex align-items-center justify-content-center fw-bold text-white shadow-sm"
              style={{
                width: 44,
                height: 44,
                fontSize: '1.15rem',
                background: 'rgba(255,255,255,0.16)',
                border: '1px solid rgba(255,255,255,0.22)',
              }}
            >
              {initials}
            </span>
            <div>
              <div className="fw-bold text-white fs-5 lh-1 coh-display">{displayName}</div>
              <div className="small mt-1" style={{ color: '#99f6e4' }}>
                Online Learning Campus
              </div>
            </div>
          </Link>

          <h1 className="h2 fw-bold text-white mb-3 coh-display" style={{ lineHeight: 1.2 }}>
            Welcome to {displayName}.
          </h1>
          <p className="small mb-4" style={{ color: '#ccfbf1', lineHeight: 1.7, maxWidth: 460 }}>
            Access your enrolled courses, join live cohort sessions, review lesson resources,
            and track your learning journey in one focused workspace.
          </p>

          <div className="d-flex flex-column gap-3 small">
            <div className="d-flex gap-3 align-items-start">
              <span
                className="rounded-3 d-inline-flex align-items-center justify-content-center flex-shrink-0"
                style={{ width: 34, height: 34, background: 'rgba(255,255,255,0.14)', color: '#5eead4' }}
              >
                <i className="bi bi-play-circle" />
              </span>
              <div>
                <div className="text-white fw-semibold">Interactive Classroom</div>
                <div style={{ color: '#99f6e4' }}>
                  Structured video lessons, downloadable study materials, and progress checkpoints.
                </div>
              </div>
            </div>

            <div className="d-flex gap-3 align-items-start">
              <span
                className="rounded-3 d-inline-flex align-items-center justify-content-center flex-shrink-0"
                style={{ width: 34, height: 34, background: 'rgba(255,255,255,0.14)', color: '#fde68a' }}
              >
                <i className="bi bi-calendar-event" />
              </span>
              <div>
                <div className="text-white fw-semibold">Live Sessions &amp; Cohorts</div>
                <div style={{ color: '#99f6e4' }}>
                  Stay aligned with your instructors and upcoming class schedule.
                </div>
              </div>
            </div>
          </div>

          <div className="mt-5">
            <Link
              to={`/academy/${academyId}/catalog`}
              className="btn btn-outline-light btn-sm px-3 d-inline-flex align-items-center gap-2"
            >
              <i className="bi bi-arrow-left" />
              <span>Browse Course Catalog</span>
            </Link>
          </div>
        </div>

        <div
          className="pt-3 border-top small"
          style={{ borderColor: 'rgba(255,255,255,0.16)', color: '#99f6e4' }}
        >
          {displayName} · Student &amp; Instructor Portal
        </div>
      </div>

      {/* Right Clean Auth Card */}
      <div className="coh-auth-form-pane">
        <div className="w-100 coh-page-enter" style={{ maxWidth: 440 }}>
          <div className="d-flex d-lg-none align-items-center justify-content-between mb-3">
            <div className="d-flex align-items-center gap-2">
              <span className="coh-brand-mark" style={{ background: '#0f766e' }}>
                {initials}
              </span>
              <span className="fw-bold coh-display">{displayName}</span>
            </div>
            <Link to={`/academy/${academyId}/catalog`} className="btn btn-light border btn-sm">
              Courses
            </Link>
          </div>

          {brandingError && (
            <div className="mb-3">
              <AlertBanner error={brandingError} onDismiss={() => setBrandingError(null)} />
            </div>
          )}

          <div className="coh-card p-4 shadow-sm">
            <div className="mb-3">
              <h5 className="fw-bold mb-1">
                {mfaChallengeId
                  ? 'Two-Step Verification'
                  : mode === 'register'
                    ? 'Create Student Account'
                    : mode === 'recovery'
                      ? 'Reset Your Password'
                      : mode === 'verify'
                        ? 'Verify Your Email'
                        : `Sign in to ${displayName}`}
              </h5>
              <p className="small text-muted mb-0">
                {mode === 'register'
                  ? 'Join as a student to browse cohorts and start learning.'
                  : mode === 'signin'
                    ? 'For students and instructors.'
                    : 'Keep your academy account secure and verified.'}
              </p>
            </div>

            {!mfaChallengeId && (mode === 'signin' || mode === 'register') && (
              <div className="coh-segmented w-100 d-flex mb-3">
                <button
                  type="button"
                  className={`flex-fill ${mode === 'signin' ? 'active' : ''}`}
                  onClick={() => { setMode('signin'); setLocalError(null); setLocalSuccess(null); }}
                >
                  Sign In
                </button>
                <button
                  type="button"
                  className={`flex-fill ${mode === 'register' ? 'active' : ''}`}
                  onClick={() => { setMode('register'); setLocalError(null); setLocalSuccess(null); }}
                >
                  Student Sign Up
                </button>
              </div>
            )}

            <AlertBanner
              error={activeError}
              success={localSuccess}
              onDismiss={() => {
                dispatch(clearAuthError());
                setLocalError(null);
                setLocalSuccess(null);
              }}
            />

            {showResendButton && email.trim() && mode === 'signin' && (
              <div className="mb-3">
                <button
                  type="button"
                  className="btn btn-outline-primary btn-sm w-100"
                  disabled={busy}
                  onClick={handleResend}
                >
                  <i className="bi bi-envelope-arrow-up me-1" />
                  Resend Verification Email to {email.trim()}
                </button>
              </div>
            )}

            {mfaChallengeId ? (
              <form onSubmit={handleMfaVerify}>
                <p className="small text-muted mb-3">
                  Enter the 6-digit code from your authenticator app or a recovery code.
                </p>
                <div className="mb-3">
                  <label className="form-label small fw-semibold">
                    {useRecoveryCode ? 'Recovery Code' : 'Verification Code'}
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
                    id="campusRecoveryCheck"
                    type="checkbox"
                    className="form-check-input"
                    checked={useRecoveryCode}
                    onChange={(e) => setUseRecoveryCode(e.target.checked)}
                  />
                  <label className="form-check-label small" htmlFor="campusRecoveryCheck">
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
                  <button type="submit" className="btn btn-teal btn-sm flex-grow-1" disabled={loading}>
                    {loading ? 'Verifying...' : 'Verify & Continue'}
                  </button>
                </div>
              </form>
            ) : mode === 'signin' ? (
              <form onSubmit={handleSignIn}>
                <div className="mb-3">
                  <label className="form-label small fw-semibold">Email Address</label>
                  <input
                    type="email"
                    className="form-control"
                    placeholder="you@example.com"
                    value={email}
                    onChange={(e) => setEmail(e.target.value)}
                    autoComplete="email"
                    required
                  />
                </div>
                <div className="mb-2">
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
                      aria-label={showPassword ? 'Hide password' : 'Show password'}
                    >
                      <i className={`bi ${showPassword ? 'bi-eye-slash' : 'bi-eye'}`} />
                    </button>
                  </div>
                </div>
                <div className="d-flex justify-content-between align-items-center mb-3 small">
                  <button
                    type="button"
                    className="btn btn-link btn-sm p-0 text-decoration-none"
                    onClick={() => { setMode('verify'); setLocalError(null); setLocalSuccess(null); }}
                  >
                    Need to verify email?
                  </button>
                  <button
                    type="button"
                    className="btn btn-link btn-sm p-0 text-decoration-none"
                    onClick={() => { setMode('recovery'); setLocalError(null); setLocalSuccess(null); }}
                  >
                    Forgot password?
                  </button>
                </div>
                <button type="submit" className="btn btn-teal w-100 py-2" disabled={loading}>
                  {loading ? (
                    <>
                      <span className="spinner-border spinner-border-sm me-2" />
                      Signing in...
                    </>
                  ) : (
                    'Sign In'
                  )}
                </button>
              </form>
            ) : mode === 'register' ? (
              <form onSubmit={handleRegisterStudent}>
                <div className="mb-2">
                  <label className="form-label small fw-semibold">Full Name</label>
                  <input
                    type="text"
                    className="form-control"
                    placeholder="Your full name"
                    value={regName}
                    onChange={(e) => setRegName(e.target.value)}
                    required
                  />
                </div>
                <div className="mb-2">
                  <label className="form-label small fw-semibold">Email Address</label>
                  <input
                    type="email"
                    className="form-control"
                    placeholder="you@example.com"
                    value={regEmail}
                    onChange={(e) => setRegEmail(e.target.value)}
                    autoComplete="email"
                    required
                  />
                </div>
                <div className="mb-3">
                  <label className="form-label small fw-semibold">Password</label>
                  <input
                    type="password"
                    className="form-control"
                    placeholder="Create a password (min 8 chars)"
                    value={regPassword}
                    onChange={(e) => setRegPassword(e.target.value)}
                    autoComplete="new-password"
                    required
                  />
                  {regPassword && (
                    <div className="coh-progress mt-2" style={{ height: 5 }}>
                      <div
                        className={`coh-progress-bar ${regStrength.valid ? 'teal' : 'amber'}`}
                        style={{ width: `${regStrength.pct}%` }}
                      />
                    </div>
                  )}
                  <div className="form-text small">
                    At least 8 characters with uppercase, lowercase, and a number.
                  </div>
                </div>
                <button
                  type="submit"
                  className="btn btn-teal w-100 py-2"
                  disabled={busy || !regStrength.valid}
                >
                  {busy ? 'Creating Account...' : 'Create Student Account'}
                </button>
                <p className="small text-muted text-center mt-3 mb-0">
                  Are you an instructor? Sign in with the account provided by your academy.
                </p>
              </form>
            ) : mode === 'recovery' ? (
              <div>
                <form onSubmit={handleForgot} className="mb-3 pb-3 border-bottom">
                  <div className="small fw-semibold mb-2">1. Request a reset link</div>
                  <div className="input-group input-group-sm">
                    <input
                      type="email"
                      className="form-control"
                      placeholder="Your account email"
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
                  <div className="small fw-semibold mb-2">2. Set a new password</div>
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
                  <button type="submit" className="btn btn-teal btn-sm w-100 py-2" disabled={busy}>
                    {busy ? 'Updating...' : 'Reset Password'}
                  </button>
                </form>
                <div className="text-center mt-3">
                  <button
                    type="button"
                    className="btn btn-link btn-sm p-0 text-decoration-none"
                    onClick={() => setMode('signin')}
                  >
                    Back to Sign In
                  </button>
                </div>
              </div>
            ) : (
              <form onSubmit={handleVerifyEmail}>
                <div className="mb-2">
                  <label className="form-label small fw-semibold">Email Address</label>
                  <input
                    type="email"
                    className="form-control form-control-sm"
                    placeholder="you@example.com"
                    value={email}
                    onChange={(e) => setEmail(e.target.value)}
                    required
                  />
                </div>
                <div className="mb-3">
                  <label className="form-label small fw-semibold">Verification Code / Token</label>
                  <textarea
                    rows="2"
                    className="form-control form-control-sm font-mono"
                    placeholder="Paste verification token from your email"
                    value={verifyToken}
                    onChange={(e) => setVerifyToken(e.target.value)}
                    required
                  />
                </div>
                <div className="d-grid gap-2">
                  <button type="submit" className="btn btn-teal btn-sm py-2" disabled={busy}>
                    {busy ? 'Confirming...' : 'Confirm Email'}
                  </button>
                  <button
                    type="button"
                    className="btn btn-light border btn-sm"
                    disabled={busy || !email.trim()}
                    onClick={handleResend}
                  >
                    Resend Confirmation Email
                  </button>
                  <button
                    type="button"
                    className="btn btn-link btn-sm p-0 text-decoration-none mt-1"
                    onClick={() => setMode('signin')}
                  >
                    Back to Sign In
                  </button>
                </div>
              </form>
            )}
          </div>
        </div>
      </div>
    </div>
  );
}
