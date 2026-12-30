import React, { useEffect, useState } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { iamApi } from '../api/iamApi';
import { extractApiError } from '../api/axiosClient';
import { DEFAULT_IDS, IDENTITY_CONTEXTS } from '../constants/iamConstants';
import AlertBanner from '../components/common/AlertBanner';

export default function VerifyEmailPage() {
  const [searchParams] = useSearchParams();

  const initialContext = ['platform', 'tenant', 'academy'].includes(
    (searchParams.get('context') || '').toLowerCase()
  )
    ? searchParams.get('context').toLowerCase()
    : 'platform';

  const [context, setContext] = useState(initialContext);
  const [academyId, setAcademyId] = useState(searchParams.get('academyId') || DEFAULT_IDS.academyId);
  const [email, setEmail] = useState(searchParams.get('email') || '');
  const [token, setToken] = useState(searchParams.get('token') || '');
  const [busy, setBusy] = useState(false);
  const [verified, setVerified] = useState(false);
  const [error, setError] = useState(null);
  const [success, setSuccess] = useState(null);

  useEffect(() => {
    const paramEmail = searchParams.get('email');
    const paramToken = searchParams.get('token');
    if (paramEmail && paramToken && !verified) {
      handleVerify();
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  const handleVerify = async (e) => {
    e?.preventDefault();
    setError(null);
    setSuccess(null);
    setBusy(true);
    try {
      await iamApi.verifyEmail({
        context,
        academyId: academyId.trim(),
        email: email.trim(),
        token: token.trim(),
      });
      setVerified(true);
      setSuccess('Your email address is confirmed and your account is now active. You can sign in right away.');
    } catch (err) {
      setError(extractApiError(err));
    } finally {
      setBusy(false);
    }
  };

  const handleResend = async () => {
    if (!email.trim()) return;
    setError(null);
    setSuccess(null);
    setBusy(true);
    try {
      await iamApi.resendEmailVerification({
        context,
        academyId: academyId.trim(),
        email: email.trim(),
      });
      setSuccess(
        'If an unconfirmed account exists for this email, a fresh confirmation link has been sent. Check Mailpit at http://localhost:8025.'
      );
    } catch (err) {
      setError(extractApiError(err));
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="min-vh-100 d-flex align-items-center justify-content-center p-4" style={{ background: 'var(--coh-bg)' }}>
      <div className="coh-card p-4 w-100" style={{ maxWidth: 480 }}>
        <div className="d-flex align-items-center gap-2 mb-3">
          <span
            className="d-inline-flex align-items-center justify-content-center rounded-2 text-white fw-bold"
            style={{ width: 32, height: 32, background: 'var(--coh-accent)' }}
          >
            C
          </span>
          <div>
            <h5 className="fw-bold mb-0">Confirm Email Address</h5>
            <div className="small text-muted">Activate your Cohesio account</div>
          </div>
        </div>

        <AlertBanner error={error} success={success} onDismiss={() => { setError(null); setSuccess(null); }} />

        {verified ? (
          <div className="text-center py-3">
            <i className="bi bi-patch-check-fill text-success fs-1 d-block mb-2" />
            <p className="small text-secondary mb-3">
              Email verified for <strong>{email}</strong> ({IDENTITY_CONTEXTS[context]?.label}).
            </p>
            <Link to="/login" className="btn btn-primary btn-sm px-4">
              Continue to Sign In
            </Link>
          </div>
        ) : (
          <form onSubmit={handleVerify}>
            <div className="mb-3">
              <label className="form-label small fw-semibold">Identity Plane</label>
              <select
                className="form-select form-select-sm"
                value={context}
                onChange={(e) => setContext(e.target.value)}
              >
                {Object.values(IDENTITY_CONTEXTS).map((c) => (
                  <option key={c.key} value={c.key}>
                    {c.label}
                  </option>
                ))}
              </select>
            </div>

            {context === 'academy' && (
              <div className="mb-3">
                <label className="form-label small fw-semibold">Academy ID</label>
                <input
                  type="text"
                  className="form-control form-control-sm font-mono"
                  value={academyId}
                  onChange={(e) => setAcademyId(e.target.value)}
                  required
                />
              </div>
            )}

            <div className="mb-3">
              <label className="form-label small fw-semibold">Email Address</label>
              <input
                type="email"
                className="form-control form-control-sm"
                value={email}
                onChange={(e) => setEmail(e.target.value)}
                required
              />
            </div>

            <div className="mb-4">
              <label className="form-label small fw-semibold">Verification Token</label>
              <textarea
                rows="2"
                className="form-control form-control-sm font-mono"
                placeholder="Paste single-use token from Mailpit (http://localhost:8025)"
                value={token}
                onChange={(e) => setToken(e.target.value)}
                required
              />
            </div>

            <div className="d-grid gap-2">
              <button type="submit" className="btn btn-primary btn-sm py-2" disabled={busy}>
                {busy ? 'Verifying...' : 'Verify Email & Activate Account'}
              </button>
              <div className="d-flex justify-content-between align-items-center pt-2">
                <button
                  type="button"
                  className="btn btn-link btn-sm p-0 text-decoration-none"
                  disabled={busy || !email.trim()}
                  onClick={handleResend}
                >
                  Resend verification email
                </button>
                <Link to="/login" className="small text-decoration-none">
                  Back to Sign In
                </Link>
              </div>
            </div>
          </form>
        )}
      </div>
    </div>
  );
}
