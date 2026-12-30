import React, { useMemo, useState } from 'react';
import { useDispatch, useSelector } from 'react-redux';
import AppModal from '../common/AppModal';
import { provisionUserThunk } from '../../features/users/usersSlice';
import { IDENTITY_CONTEXTS } from '../../constants/iamConstants';
import { evaluatePasswordStrength } from '../../utils/formatters';

export default function ProvisionUserModal({ open, onClose }) {
  const dispatch = useDispatch();
  const { context, tenantId, academyId } = useSelector((s) => s.auth);
  const { submitting } = useSelector((s) => s.users);
  const ctxMeta = IDENTITY_CONTEXTS[context];

  const [email, setEmail] = useState('');
  const [displayName, setDisplayName] = useState('');
  const [initialPassword, setInitialPassword] = useState('');
  const [showPassword, setShowPassword] = useState(false);
  const [requireEmailConfirmation, setRequireEmailConfirmation] = useState(true);
  const [activateImmediately, setActivateImmediately] = useState(false);

  const strength = useMemo(
    () => evaluatePasswordStrength(initialPassword, context),
    [initialPassword, context]
  );

  const resetForm = () => {
    setEmail('');
    setDisplayName('');
    setInitialPassword('');
    setShowPassword(false);
    setRequireEmailConfirmation(true);
    setActivateImmediately(false);
  };

  const handleClose = () => {
    resetForm();
    onClose?.();
  };

  const handleSubmit = async (e) => {
    e.preventDefault();
    const res = await dispatch(
      provisionUserThunk({
        email: email.trim(),
        displayName: displayName.trim(),
        initialPassword,
        activateImmediately: requireEmailConfirmation ? false : activateImmediately,
        requireEmailConfirmation,
      })
    );
    if (provisionUserThunk.fulfilled.match(res)) {
      handleClose();
    }
  };

  const barClass =
    strength.pct === 100
      ? 'bg-success'
      : strength.pct >= 60
        ? 'bg-warning'
        : 'bg-danger';

  return (
    <AppModal
      open={open}
      title={`Provision ${ctxMeta.userEntityLabel}`}
      subtitle={`Creates an identity in ${ctxMeta.label} with an idempotent server key.`}
      onClose={handleClose}
      size="md"
    >
      <form onSubmit={handleSubmit}>
        <div className="mb-3">
          <label className="form-label small fw-semibold">Display Name</label>
          <input
            type="text"
            className="form-control form-control-sm"
            placeholder={
              context === 'platform'
                ? 'e.g. Nadia Mansour (Platform SRE)'
                : context === 'tenant'
                  ? 'e.g. Omar Khaled (Tenant Billing)'
                  : 'e.g. Dr. Sara Nabil (Instructor)'
            }
            value={displayName}
            onChange={(e) => setDisplayName(e.target.value)}
            required
          />
        </div>

        <div className="mb-3">
          <label className="form-label small fw-semibold">Email Address</label>
          <input
            type="email"
            className="form-control form-control-sm"
            placeholder="user@organization.com"
            value={email}
            onChange={(e) => setEmail(e.target.value)}
            required
          />
        </div>

        <div className="mb-3">
          <label className="form-label small fw-semibold d-flex justify-content-between">
            <span>Initial Password</span>
            <span className="text-muted fw-normal">{strength.passed}/{strength.total} rules met</span>
          </label>
          <div className="input-group input-group-sm">
            <input
              type={showPassword ? 'text' : 'password'}
              className="form-control font-mono"
              value={initialPassword}
              onChange={(e) => setInitialPassword(e.target.value)}
              placeholder="Enter strong temporary password"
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

          <div className="progress mt-2" style={{ height: 5 }}>
            <div className={`progress-bar ${barClass}`} style={{ width: `${strength.pct}%` }} />
          </div>

          <div className="d-flex flex-wrap gap-2 mt-2">
            {strength.checks.map((c) => (
              <span
                key={c.label}
                className={`small d-inline-flex align-items-center gap-1 ${
                  c.ok ? 'text-success' : 'text-muted'
                }`}
                style={{ fontSize: '0.74rem' }}
              >
                <i className={`bi ${c.ok ? 'bi-check-circle-fill' : 'bi-circle'}`} />
                {c.label}
              </span>
            ))}
          </div>
        </div>

        {context !== 'platform' && (
          <div className="p-2 px-3 rounded bg-light border small text-muted mb-3">
            <i className="bi bi-diagram-3 me-2" />
            {context === 'tenant' ? (
              <>
                Initial Tenant Membership will bind to <code className="text-dark">{tenantId}</code>.
              </>
            ) : (
              <>
                Account will be isolated inside Academy <code className="text-dark">{academyId}</code>.
              </>
            )}
          </div>
        )}

        <div className="form-check form-switch mb-2">
          <input
            id="provisionRequireConfirm"
            className="form-check-input"
            type="checkbox"
            checked={requireEmailConfirmation}
            onChange={(e) => {
              const checked = e.target.checked;
              setRequireEmailConfirmation(checked);
              if (checked) setActivateImmediately(false);
            }}
          />
          <label className="form-check-label small fw-medium" htmlFor="provisionRequireConfirm">
            Require email confirmation (sends Welcome + Verification email via Outbox)
          </label>
        </div>

        {requireEmailConfirmation ? (
          <div className="p-2 px-3 rounded bg-primary bg-opacity-10 border border-primary-subtle small text-dark mb-4">
            <i className="bi bi-envelope-check me-2 text-primary" />
            Account starts as <strong>Pending</strong>. The user must click the confirmation link in{' '}
            <a href="http://localhost:8025" target="_blank" rel="noreferrer" className="fw-semibold">
              Mailpit (localhost:8025)
            </a>{' '}
            before signing in.
          </div>
        ) : (
          <div className="form-check form-switch mb-4">
            <input
              id="provisionActivateNow"
              className="form-check-input"
              type="checkbox"
              checked={activateImmediately}
              onChange={(e) => setActivateImmediately(e.target.checked)}
            />
            <label className="form-check-label small" htmlFor="provisionActivateNow">
              Activate immediately without email verification
            </label>
          </div>
        )}

        <div className="d-flex justify-content-end gap-2 pt-2 border-top">
          <button type="button" className="btn btn-light border btn-sm" onClick={handleClose}>
            Cancel
          </button>
          <button
            type="submit"
            className="btn btn-primary btn-sm px-3"
            disabled={submitting || !strength.valid || !email.trim() || !displayName.trim()}
          >
            {submitting ? 'Provisioning...' : `Create ${ctxMeta.userEntityLabel}`}
          </button>
        </div>
      </form>
    </AppModal>
  );
}
