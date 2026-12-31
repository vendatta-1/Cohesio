import React, { useCallback, useEffect, useState } from 'react';
import { useDispatch, useSelector } from 'react-redux';
import { iamApi } from '../api/iamApi';
import { extractApiError } from '../api/axiosClient';
import { pushToast } from '../features/ui/uiSlice';
import { setScopeIds } from '../features/auth/authSlice';
import {
  ACADEMY_ACCOUNT_STATUS_LABELS,
  ACCOUNT_STATUS_LABELS,
  IDENTITY_CONTEXTS,
} from '../constants/iamConstants';
import CopyIdChip from '../components/common/CopyIdChip';
import AlertBanner from '../components/common/AlertBanner';
import AppModal from '../components/common/AppModal';
import DetailDrawer from '../components/common/DetailDrawer';
import { formatUtc } from '../utils/formatters';

const TENANT_STATUS = { 1: 'Active', 2: 'Suspended', 3: 'Archived' };
const ACADEMY_STATUS = { 0: 'Provisioning', 1: 'Active', 2: 'Suspended', 3: 'Archived' };
const BRANCH_STATUS = { 1: 'Active', 2: 'Suspended', 3: 'Archived' };

function SimpleStatusPill({ label }) {
  const cls =
    label === 'Active' || label === 'Confirmed'
      ? 'coh-status-active'
      : label === 'Provisioning' || label === 'Pending'
        ? 'coh-status-pending'
        : label === 'Suspended' || label === 'Locked'
          ? 'coh-status-suspended'
          : 'coh-status-inactive';
  return (
    <span className={`coh-status-pill ${cls}`}>
      <span className="coh-status-dot" />
      {label}
    </span>
  );
}

export default function AcademiesPage() {
  const dispatch = useDispatch();
  const { context, tenantId } = useSelector((s) => s.auth);

  // Platform Tenants state
  const [tenants, setTenants] = useState([]);
  const [tenantModalOpen, setTenantModalOpen] = useState(false);
  const [tName, setTName] = useState('');
  const [tLegalName, setTLegalName] = useState('');
  const [tOrgType, setTOrgType] = useState('Education');
  const [tAdminEmail, setTAdminEmail] = useState('');
  const [tAdminName, setTAdminName] = useState('');
  const [tAdminPassword, setTAdminPassword] = useState('');
  const [tAdminRequireEmail, setTAdminRequireEmail] = useState(true);

  // Platform Tenant Admins Drawer state
  const [selectedTenant, setSelectedTenant] = useState(null);
  const [tenantAdmins, setTenantAdmins] = useState([]);
  const [tenantAdminsLoading, setTenantAdminsLoading] = useState(false);
  const [drawerAdminEmail, setDrawerAdminEmail] = useState('');
  const [drawerAdminName, setDrawerAdminName] = useState('');
  const [drawerAdminPassword, setDrawerAdminPassword] = useState('');
  const [drawerAdminRequireEmail, setDrawerAdminRequireEmail] = useState(true);

  // Tenant Academies & Branches state
  const [academies, setAcademies] = useState([]);
  const [selectedAcademyId, setSelectedAcademyId] = useState(null);
  const [branches, setBranches] = useState([]);
  const [academyAdmins, setAcademyAdmins] = useState([]);
  const [academyAdminsLoading, setAcademyAdminsLoading] = useState(false);
  const [usage, setUsage] = useState(null);
  const [academyModalOpen, setAcademyModalOpen] = useState(false);
  const [branchModalOpen, setBranchModalOpen] = useState(false);
  const [adminModalOpen, setAdminModalOpen] = useState(false);
  const [domainHostname, setDomainHostname] = useState('');

  // Create Academy form
  const [aName, setAName] = useState('');
  const [aDisplayName, setADisplayName] = useState('');
  const [aHostname, setAHostname] = useState('');
  const [aDbId, setADbId] = useState('');
  const [aAdminEmail, setAAdminEmail] = useState('');
  const [aAdminName, setAAdminName] = useState('');
  const [aAdminPassword, setAAdminPassword] = useState('');
  const [aAdminRequireEmail, setAAdminRequireEmail] = useState(true);

  // Add Academy Admin Modal form
  const [newAdminEmail, setNewAdminEmail] = useState('');
  const [newAdminName, setNewAdminName] = useState('');
  const [newAdminPassword, setNewAdminPassword] = useState('');
  const [newAdminRequireEmail, setNewAdminRequireEmail] = useState(true);

  // Create Branch form
  const [bName, setBName] = useState('');
  const [bCode, setBCode] = useState('');
  const [bLocation, setBLocation] = useState('');

  const [loading, setLoading] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [resendingEmail, setResendingEmail] = useState(null);
  const [error, setError] = useState(null);
  const [lastCreatedAdminId, setLastCreatedAdminId] = useState(null);

  const loadPlatformTenants = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const res = await iamApi.listTenants();
      setTenants(Array.isArray(res.data) ? res.data : []);
    } catch (err) {
      setError(extractApiError(err));
    } finally {
      setLoading(false);
    }
  }, []);

  const loadTenantAdmins = useCallback(async (id) => {
    if (!id) {
      setTenantAdmins([]);
      return;
    }
    setTenantAdminsLoading(true);
    try {
      const res = await iamApi.listTenantAdministrators(id);
      setTenantAdmins(Array.isArray(res.data) ? res.data : []);
    } catch (err) {
      setError(extractApiError(err));
      setTenantAdmins([]);
    } finally {
      setTenantAdminsLoading(false);
    }
  }, []);

  const loadTenantAcademies = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const [acadRes, usageRes] = await Promise.all([
        iamApi.listAcademies(tenantId),
        iamApi.getTenantBillingUsage().catch(() => ({ data: null })),
      ]);
      const list = Array.isArray(acadRes.data) ? acadRes.data : [];
      setAcademies(list);
      setUsage(usageRes.data);
      if (list.length > 0 && (!selectedAcademyId || !list.some((a) => a.id === selectedAcademyId))) {
        setSelectedAcademyId(list[0].id);
      }
    } catch (err) {
      setError(extractApiError(err));
    } finally {
      setLoading(false);
    }
  }, [tenantId, selectedAcademyId]);

  const loadBranches = useCallback(async (academyId) => {
    if (!academyId) {
      setBranches([]);
      return;
    }
    try {
      const res = await iamApi.listBranches(academyId);
      setBranches(Array.isArray(res.data) ? res.data : []);
    } catch (err) {
      setError(extractApiError(err));
    }
  }, []);

  const loadAcademyAdmins = useCallback(async (academyId) => {
    if (!academyId) {
      setAcademyAdmins([]);
      return;
    }
    setAcademyAdminsLoading(true);
    try {
      const res = await iamApi.listAcademyAdministrators(academyId);
      setAcademyAdmins(Array.isArray(res.data) ? res.data : []);
    } catch (err) {
      setError(extractApiError(err));
      setAcademyAdmins([]);
    } finally {
      setAcademyAdminsLoading(false);
    }
  }, []);

  useEffect(() => {
    if (context === 'platform') {
      loadPlatformTenants();
    } else if (context === 'tenant') {
      loadTenantAcademies();
    }
  }, [context, loadPlatformTenants, loadTenantAcademies]);

  useEffect(() => {
    if (context === 'tenant' && selectedAcademyId) {
      loadBranches(selectedAcademyId);
      loadAcademyAdmins(selectedAcademyId);
    }
  }, [context, selectedAcademyId, loadBranches, loadAcademyAdmins]);

  const handleCopyLink = async (path, label, academyDisplayName) => {
    const link = `${window.location.origin}${path}`;
    try {
      await navigator.clipboard.writeText(link);
      dispatch(
        pushToast({
          variant: 'success',
          title: `${label} copied`,
          message: `Copied ${label.toLowerCase()} for ${academyDisplayName}.`,
        })
      );
    } catch {
      dispatch(
        pushToast({
          variant: 'info',
          title: label,
          message: link,
        })
      );
    }
  };

  const handleResendVerification = async ({ targetContext, academyId, email }) => {
    setResendingEmail(email);
    setError(null);
    try {
      await iamApi.resendEmailVerification({ context: targetContext, academyId, email });
      dispatch(
        pushToast({
          variant: 'success',
          title: 'Verification email sent',
          message: `Dispatched a fresh confirmation link to ${email}.`,
        })
      );
    } catch (err) {
      setError(extractApiError(err));
    } finally {
      setResendingEmail(null);
    }
  };

  const handleCreateTenant = async (e) => {
    e.preventDefault();
    setSubmitting(true);
    setError(null);
    try {
      const res = await iamApi.createTenant({
        name: tName.trim(),
        legalName: tLegalName.trim(),
        organizationType: tOrgType.trim(),
      });
      const createdTenantId = typeof res.data === 'object' ? res.data?.id : res.data;
      const shouldBootstrapAdmin = Boolean(tAdminEmail.trim());
      let adminMessage = `Organization '${tName.trim()}' (${String(createdTenantId).slice(0, 8)}) is active.`;

      if (shouldBootstrapAdmin) {
        try {
          const adminRes = await iamApi.bootstrapTenantAdministrator({
            tenantId: createdTenantId,
            email: tAdminEmail.trim(),
            displayName: tAdminName.trim() || tAdminEmail.trim().split('@')[0],
            initialPassword: tAdminPassword,
            activateImmediately: true,
            requireEmailConfirmation: tAdminRequireEmail,
          });
          setLastCreatedAdminId(typeof adminRes.data === 'object' ? adminRes.data?.id : adminRes.data);
          adminMessage = tAdminRequireEmail
            ? `Created '${tName.trim()}' and sent a confirmation email to ${tAdminEmail.trim()}.`
            : `Created '${tName.trim()}' with active Tenant Admin ${tAdminEmail.trim()}.`;
        } catch (adminErr) {
          setError(extractApiError(adminErr));
          dispatch(
            pushToast({
              variant: 'warning',
              title: 'Tenant created — admin setup incomplete',
              message: 'Open Manage Admins on the new tenant row to retry creating the initial administrator.',
            })
          );
          setTenantModalOpen(false);
          setTName('');
          setTLegalName('');
          setTAdminEmail('');
          setTAdminName('');
          setTAdminPassword('');
          setTAdminRequireEmail(true);
          await loadPlatformTenants();
          return;
        }
      }

      dispatch(
        pushToast({
          variant: 'success',
          title: 'Tenant created',
          message: adminMessage,
        })
      );
      setTenantModalOpen(false);
      setTName('');
      setTLegalName('');
      setTAdminEmail('');
      setTAdminName('');
      setTAdminPassword('');
      setTAdminRequireEmail(true);
      await loadPlatformTenants();
    } catch (err) {
      setError(extractApiError(err));
    } finally {
      setSubmitting(false);
    }
  };

  const handleOpenTenantAdmins = (tenant) => {
    setSelectedTenant(tenant);
    setDrawerAdminEmail('');
    setDrawerAdminName('');
    setDrawerAdminPassword('');
    setDrawerAdminRequireEmail(true);
    setError(null);
    loadTenantAdmins(tenant.id);
  };

  const handleBootstrapTenantAdmin = async (e) => {
    e.preventDefault();
    if (!selectedTenant) return;
    setSubmitting(true);
    setError(null);
    try {
      const res = await iamApi.bootstrapTenantAdministrator({
        tenantId: selectedTenant.id,
        email: drawerAdminEmail.trim(),
        displayName: drawerAdminName.trim() || drawerAdminEmail.trim().split('@')[0],
        initialPassword: drawerAdminPassword,
        activateImmediately: true,
        requireEmailConfirmation: drawerAdminRequireEmail,
      });
      setLastCreatedAdminId(typeof res.data === 'object' ? res.data?.id : res.data);
      dispatch(
        pushToast({
          variant: 'success',
          title: 'Tenant admin added',
          message: drawerAdminRequireEmail
            ? `Confirmation email sent to ${drawerAdminEmail.trim()}.`
            : `${drawerAdminEmail.trim()} can sign in immediately as Tenant Admin.`,
        })
      );
      setDrawerAdminEmail('');
      setDrawerAdminName('');
      setDrawerAdminPassword('');
      setDrawerAdminRequireEmail(true);
      await loadTenantAdmins(selectedTenant.id);
    } catch (err) {
      setError(extractApiError(err));
    } finally {
      setSubmitting(false);
    }
  };

  const handleTenantLifecycle = async (id, action) => {
    try {
      if (action === 'suspend') await iamApi.suspendTenant(id);
      else await iamApi.reactivateTenant(id);
      dispatch(pushToast({ variant: 'success', title: `Tenant ${action}d`, message: 'Status updated.' }));
      await loadPlatformTenants();
    } catch (err) {
      setError(extractApiError(err));
    }
  };

  const handleCreateAcademy = async (e) => {
    e.preventDefault();
    setSubmitting(true);
    setError(null);
    try {
      const res = await iamApi.createAcademy({
        tenantId,
        name: aName.trim(),
        displayName: aDisplayName.trim() || aName.trim(),
        primaryHostname: aHostname.trim(),
        databaseIdentifier: aDbId.trim(),
      });
      const createdId = typeof res.data === 'object' ? res.data?.id : res.data;
      const shouldBootstrapAdmin = Boolean(aAdminEmail.trim());
      let adminBootstrapError = null;
      let adminBootstrapMessage = `Created '${aName.trim()}' with dedicated database registration.`;

      if (shouldBootstrapAdmin) {
        try {
          const adminRes = await iamApi.bootstrapAcademyAdministrator({
            academyId: createdId,
            email: aAdminEmail.trim(),
            displayName: aAdminName.trim() || aAdminEmail.trim().split('@')[0],
            initialPassword: aAdminPassword,
            activateImmediately: true,
            requireEmailConfirmation: aAdminRequireEmail,
          });
          setLastCreatedAdminId(typeof adminRes.data === 'object' ? adminRes.data?.id : adminRes.data);
          adminBootstrapMessage = aAdminRequireEmail
            ? `Provisioned '${aName.trim()}' and sent a welcome verification email to ${aAdminEmail.trim()}.`
            : `Provisioned '${aName.trim()}' with active Academy Admin ${aAdminEmail.trim()}.`;
        } catch (adminErr) {
          adminBootstrapError = extractApiError(adminErr);
        }
      }

      setAcademyModalOpen(false);
      setAName('');
      setADisplayName('');
      setAHostname('');
      setADbId('');
      setAAdminEmail('');
      setAAdminName('');
      setAAdminPassword('');
      setAAdminRequireEmail(true);
      setSelectedAcademyId(createdId);
      await loadTenantAcademies();
      await loadAcademyAdmins(createdId);

      if (adminBootstrapError) {
        setError(adminBootstrapError);
        dispatch(
          pushToast({
            variant: 'warning',
            title: 'Academy created — admin setup incomplete',
            message: 'Use "Add Academy Admin" on the selected academy to retry provisioning.',
          })
        );
      } else {
        dispatch(
          pushToast({
            variant: 'success',
            title: 'Academy provisioned',
            message: adminBootstrapMessage,
          })
        );
      }
    } catch (err) {
      setError(extractApiError(err));
    } finally {
      setSubmitting(false);
    }
  };

  const handleBootstrapAcademyAdmin = async (e) => {
    e.preventDefault();
    if (!selectedAcademyId) return;
    setSubmitting(true);
    setError(null);
    try {
      const res = await iamApi.bootstrapAcademyAdministrator({
        academyId: selectedAcademyId,
        email: newAdminEmail.trim(),
        displayName: newAdminName.trim() || newAdminEmail.trim().split('@')[0],
        initialPassword: newAdminPassword,
        activateImmediately: true,
        requireEmailConfirmation: newAdminRequireEmail,
      });
      setLastCreatedAdminId(typeof res.data === 'object' ? res.data?.id : res.data);
      dispatch(
        pushToast({
          variant: 'success',
          title: 'Academy admin provisioned',
          message: newAdminRequireEmail
            ? `Verification email sent to ${newAdminEmail.trim()}. They can sign in after confirming their email.`
            : `${newAdminEmail.trim()} is active and ready to sign in with full Academy admin permissions.`,
        })
      );
      setAdminModalOpen(false);
      setNewAdminEmail('');
      setNewAdminName('');
      setNewAdminPassword('');
      setNewAdminRequireEmail(true);
      await loadAcademyAdmins(selectedAcademyId);
    } catch (err) {
      setError(extractApiError(err));
    } finally {
      setSubmitting(false);
    }
  };

  const handleCreateBranch = async (e) => {
    e.preventDefault();
    if (!selectedAcademyId) return;
    setSubmitting(true);
    setError(null);
    try {
      await iamApi.createBranch({
        academyId: selectedAcademyId,
        name: bName.trim(),
        code: bCode.trim(),
        location: bLocation.trim(),
      });
      dispatch(
        pushToast({
          variant: 'success',
          title: 'Branch created',
          message: `Branch '${bName.trim()}' added to academy.`,
        })
      );
      setBranchModalOpen(false);
      setBName('');
      setBCode('');
      setBLocation('');
      await Promise.all([loadBranches(selectedAcademyId), loadTenantAcademies()]);
    } catch (err) {
      setError(extractApiError(err));
    } finally {
      setSubmitting(false);
    }
  };

  const handleRegisterDomain = async (e) => {
    e.preventDefault();
    if (!selectedAcademyId || !domainHostname.trim()) return;
    setSubmitting(true);
    setError(null);
    try {
      await iamApi.registerAcademyDomain({
        academyId: selectedAcademyId,
        hostname: domainHostname.trim(),
        domainType: 1,
        isPrimary: false,
      });
      dispatch(
        pushToast({
          variant: 'success',
          title: 'Domain registered',
          message: `Mapped '${domainHostname.trim()}' to this academy.`,
        })
      );
      setDomainHostname('');
    } catch (err) {
      setError(extractApiError(err));
    } finally {
      setSubmitting(false);
    }
  };

  if (context === 'academy') {
    return (
      <div className="coh-card p-5 text-center">
        <i className="bi bi-building-gear fs-1 text-muted d-block mb-2" />
        <h5 className="fw-bold">Managed from Tenant Control Plane</h5>
        <p className="small text-muted mb-0">
          Creating Academies, Branches, and bootstrapping Academy Administrators requires signing into the{' '}
          <strong>Tenant IAM</strong> plane (or <strong>Platform IAM</strong> for Tenants).
        </p>
      </div>
    );
  }

  // PLATFORM VIEW: Tenants Directory + Tenant Admin Management Drawer
  if (context === 'platform') {
    return (
      <div>
        <div className="d-flex flex-wrap align-items-center justify-content-between gap-3 mb-4">
          <div>
            <h4 className="fw-bold mb-1">Customer Tenants</h4>
            <p className="text-muted small mb-0">
              Create customer organizations, bootstrap Tenant Administrators, and control operational lifecycle.
            </p>
          </div>
          <div className="d-flex gap-2">
            <button type="button" className="btn btn-light border btn-sm" onClick={loadPlatformTenants} disabled={loading}>
              <i className="bi bi-arrow-clockwise me-1" /> Refresh
            </button>
            <button type="button" className="btn btn-primary btn-sm px-3" onClick={() => setTenantModalOpen(true)}>
              <i className="bi bi-building-add me-1" /> Create Tenant
            </button>
          </div>
        </div>

        {error && <AlertBanner error={error} onDismiss={() => setError(null)} />}

        <div className="coh-card">
          <div className="table-responsive">
            <table className="table coh-table mb-0">
              <thead>
                <tr>
                  <th>Organization</th>
                  <th>Tenant ID</th>
                  <th>Type</th>
                  <th>Status</th>
                  <th>Created (UTC)</th>
                  <th className="text-end">Actions</th>
                </tr>
              </thead>
              <tbody>
                {tenants.length === 0 ? (
                  <tr>
                    <td colSpan="6" className="text-center py-5 text-muted small">
                      {loading ? 'Loading tenants...' : 'No tenants created yet.'}
                    </td>
                  </tr>
                ) : (
                  tenants.map((t) => {
                    const st = TENANT_STATUS[t.status] || String(t.status);
                    return (
                      <tr key={t.id}>
                        <td>
                          <div className="fw-semibold text-dark">{t.name}</div>
                          {t.legalName && <div className="small text-muted">{t.legalName}</div>}
                        </td>
                        <td><CopyIdChip value={t.id} /></td>
                        <td className="small text-muted">{t.organizationType || '—'}</td>
                        <td><SimpleStatusPill label={st} /></td>
                        <td className="small text-muted tabular-nums">{formatUtc(t.createdAtUtc)}</td>
                        <td className="text-end">
                          <div className="d-inline-flex gap-2">
                            <button
                              type="button"
                              className="btn btn-outline-primary btn-sm"
                              onClick={() => handleOpenTenantAdmins(t)}
                            >
                              <i className="bi bi-shield-lock me-1" /> Manage Admins
                            </button>
                            {st === 'Active' ? (
                              <button
                                type="button"
                                className="btn btn-outline-warning btn-sm"
                                onClick={() => handleTenantLifecycle(t.id, 'suspend')}
                              >
                                Suspend
                              </button>
                            ) : st === 'Suspended' ? (
                              <button
                                type="button"
                                className="btn btn-outline-success btn-sm"
                                onClick={() => handleTenantLifecycle(t.id, 'reactivate')}
                              >
                                Reactivate
                              </button>
                            ) : null}
                          </div>
                        </td>
                      </tr>
                    );
                  })
                )}
              </tbody>
            </table>
          </div>
        </div>

        <AppModal
          open={tenantModalOpen}
          title="Create Customer Tenant"
          subtitle="Optionally bootstrap the initial Tenant Administrator so they can sign in and provision Academies immediately."
          onClose={() => setTenantModalOpen(false)}
        >
          <form onSubmit={handleCreateTenant}>
            <div className="mb-3">
              <label className="form-label small fw-semibold">Tenant Name</label>
              <input className="form-control form-control-sm" value={tName} onChange={(e) => setTName(e.target.value)} required placeholder="e.g. Nile Learning Group" />
            </div>
            <div className="mb-3">
              <label className="form-label small fw-semibold">Legal Name</label>
              <input className="form-control form-control-sm" value={tLegalName} onChange={(e) => setTLegalName(e.target.value)} placeholder="e.g. Nile Learning LLC" />
            </div>
            <div className="mb-3">
              <label className="form-label small fw-semibold">Organization Type</label>
              <input className="form-control form-control-sm" value={tOrgType} onChange={(e) => setTOrgType(e.target.value)} placeholder="Education, Corporate, K-12..." />
            </div>

            <div className="border-top pt-3 mt-3 mb-3">
              <div className="d-flex align-items-center justify-content-between mb-2">
                <span className="small fw-bold text-dark">
                  <i className="bi bi-person-badge me-1 text-primary" /> Initial Tenant Administrator
                </span>
                <span className="badge text-bg-light border small fw-normal">Optional</span>
              </div>
              <div className="mb-2">
                <label className="form-label small fw-semibold">Admin Email</label>
                <input
                  type="email"
                  className="form-control form-control-sm"
                  value={tAdminEmail}
                  onChange={(e) => setTAdminEmail(e.target.value)}
                  placeholder="admin@organization.com"
                />
              </div>
              {tAdminEmail.trim() && (
                <>
                  <div className="mb-2">
                    <label className="form-label small fw-semibold">Admin Display Name</label>
                    <input
                      className="form-control form-control-sm"
                      value={tAdminName}
                      onChange={(e) => setTAdminName(e.target.value)}
                      required
                      placeholder="e.g. Nadia Mansour"
                    />
                  </div>
                  <div className="mb-2">
                    <label className="form-label small fw-semibold">Initial Password</label>
                    <input
                      type="password"
                      className="form-control form-control-sm"
                      value={tAdminPassword}
                      onChange={(e) => setTAdminPassword(e.target.value)}
                      required
                      minLength={10}
                      placeholder="Initial password"
                    />
                    <div className="form-text small">{IDENTITY_CONTEXTS.tenant.passwordHint}</div>
                  </div>
                  <div className="form-check form-switch mt-2">
                    <input
                      id="t-admin-confirm"
                      type="checkbox"
                      className="form-check-input"
                      checked={tAdminRequireEmail}
                      onChange={(e) => setTAdminRequireEmail(e.target.checked)}
                    />
                    <label htmlFor="t-admin-confirm" className="form-check-label small">
                      Require email confirmation before first sign-in
                    </label>
                  </div>
                </>
              )}
            </div>

            <div className="d-flex justify-content-end gap-2">
              <button type="button" className="btn btn-light border btn-sm" onClick={() => setTenantModalOpen(false)}>Cancel</button>
              <button type="submit" className="btn btn-primary btn-sm px-3" disabled={submitting || !tName.trim()}>
                {submitting ? 'Creating...' : 'Create Tenant'}
              </button>
            </div>
          </form>
        </AppModal>

        <DetailDrawer
          open={Boolean(selectedTenant)}
          title={selectedTenant ? `${selectedTenant.name} — Administrators` : 'Tenant Administrators'}
          subtitle={selectedTenant ? `Tenant ID: ${selectedTenant.id}` : ''}
          onClose={() => setSelectedTenant(null)}
        >
          <div className="d-flex flex-column gap-4">
            <div>
              <div className="d-flex align-items-center justify-content-between mb-2">
                <h6 className="fw-bold small text-uppercase text-muted mb-0">
                  Active Tenant Admins ({tenantAdmins.length})
                </h6>
                <button
                  type="button"
                  className="btn btn-light border btn-sm"
                  onClick={() => selectedTenant && loadTenantAdmins(selectedTenant.id)}
                  disabled={tenantAdminsLoading}
                >
                  <i className="bi bi-arrow-clockwise" />
                </button>
              </div>
              {tenantAdminsLoading ? (
                <div className="text-muted small py-3">Loading administrators...</div>
              ) : tenantAdmins.length === 0 ? (
                <div className="border rounded p-3 text-center text-muted small bg-light">
                  No Tenant Administrators assigned yet. Add one below to grant full Tenant control.
                </div>
              ) : (
                <div className="d-flex flex-column gap-2">
                  {tenantAdmins.map((admin) => (
                    <div
                      key={admin.accountId}
                      className={`border rounded p-3 ${lastCreatedAdminId === admin.accountId ? 'coh-arise' : ''}`}
                    >
                      <div className="d-flex align-items-start justify-content-between gap-2 mb-1">
                        <div className="min-w-0">
                          <div className="fw-semibold small text-dark text-truncate">
                            {admin.displayName || admin.email}
                          </div>
                          <div className="small text-muted text-truncate">{admin.email}</div>
                        </div>
                        <SimpleStatusPill label={admin.emailConfirmed ? 'Confirmed' : 'Pending'} />
                      </div>
                      <div className="d-flex flex-wrap align-items-center justify-content-between gap-2 mt-2 small text-muted">
                        <span>
                          Account: <strong>{ACCOUNT_STATUS_LABELS[admin.accountStatus] || admin.accountStatus}</strong> ·{' '}
                          Assigned {formatUtc(admin.assignedAtUtc)}
                        </span>
                        {!admin.emailConfirmed && (
                          <button
                            type="button"
                            className="btn btn-outline-primary btn-sm py-0 px-2"
                            disabled={resendingEmail === admin.email}
                            onClick={() =>
                              handleResendVerification({
                                targetContext: 'tenant',
                                email: admin.email,
                              })
                            }
                          >
                            {resendingEmail === admin.email ? 'Sending...' : 'Resend Email'}
                          </button>
                        )}
                      </div>
                    </div>
                  ))}
                </div>
              )}
            </div>

            <form onSubmit={handleBootstrapTenantAdmin} className="border-top pt-3">
              <h6 className="fw-bold small text-uppercase text-muted mb-3">
                <i className="bi bi-person-plus me-1" /> Add Tenant Administrator
              </h6>
              <div className="mb-2">
                <label className="form-label small fw-semibold">Email Address</label>
                <input
                  type="email"
                  className="form-control form-control-sm"
                  required
                  value={drawerAdminEmail}
                  onChange={(e) => setDrawerAdminEmail(e.target.value)}
                  placeholder="admin@organization.com"
                />
              </div>
              <div className="mb-2">
                <label className="form-label small fw-semibold">Display Name</label>
                <input
                  className="form-control form-control-sm"
                  required
                  value={drawerAdminName}
                  onChange={(e) => setDrawerAdminName(e.target.value)}
                  placeholder="e.g. Tariq Al-Mansoor"
                />
              </div>
              <div className="mb-2">
                <label className="form-label small fw-semibold">Initial Password</label>
                <input
                  type="password"
                  className="form-control form-control-sm"
                  required
                  minLength={10}
                  value={drawerAdminPassword}
                  onChange={(e) => setDrawerAdminPassword(e.target.value)}
                  placeholder="Initial password"
                />
                <div className="form-text small">{IDENTITY_CONTEXTS.tenant.passwordHint}</div>
              </div>
              <div className="form-check form-switch mb-3">
                <input
                  id="drawer-tenant-admin-confirm"
                  type="checkbox"
                  className="form-check-input"
                  checked={drawerAdminRequireEmail}
                  onChange={(e) => setDrawerAdminRequireEmail(e.target.checked)}
                />
                <label htmlFor="drawer-tenant-admin-confirm" className="form-check-label small">
                  Require email confirmation before first sign-in
                </label>
              </div>
              <button type="submit" className="btn btn-primary btn-sm w-100" disabled={submitting}>
                {submitting ? 'Provisioning...' : 'Provision Tenant Admin'}
              </button>
            </form>
          </div>
        </DetailDrawer>
      </div>
    );
  }

  // TENANT VIEW: Academies, Administrators & Branches Studio
  const selectedAcademy = academies.find((a) => a.id === selectedAcademyId) || null;
  const maxBranches = usage?.maxBranchesPerAcademy ?? null;
  const remainingBranches = maxBranches !== null ? Math.max(0, maxBranches - branches.length) : null;

  return (
    <div>
      <div className="d-flex flex-wrap align-items-center justify-content-between gap-3 mb-4">
        <div>
          <h4 className="fw-bold mb-1">Academies &amp; Branches</h4>
          <p className="text-muted small mb-0">
            Provision Academies with isolated database identifiers, assign Academy Administrators, register domains, and organize Branches.
          </p>
        </div>
        <div className="d-flex align-items-center gap-2">
          {usage?.maxAcademies != null && (
            <span className="badge text-bg-light border text-dark py-2 px-3 tabular-nums">
              Academies: <strong>{usage.usedAcademies}</strong> / {usage.maxAcademies} ({usage.remainingAcademies} left)
            </span>
          )}
          <button type="button" className="btn btn-light border btn-sm" onClick={loadTenantAcademies} disabled={loading}>
            <i className="bi bi-arrow-clockwise me-1" /> Refresh
          </button>
          <button type="button" className="btn btn-primary btn-sm px-3" onClick={() => setAcademyModalOpen(true)}>
            <i className="bi bi-plus-lg me-1" /> New Academy
          </button>
        </div>
      </div>

      {error && <AlertBanner error={error} onDismiss={() => setError(null)} />}

      <div className="row g-3">
        {/* Left: Academies list */}
        <div className="col-lg-4">
          <div className="coh-card overflow-hidden">
            <div className="coh-card-header bg-light">
              <span className="small fw-semibold">Academies ({academies.length})</span>
            </div>
            <div style={{ maxHeight: 580, overflowY: 'auto' }}>
              {academies.length === 0 ? (
                <div className="p-4 text-center text-muted small">
                  {loading ? 'Loading academies...' : 'No academies created yet.'}
                </div>
              ) : (
                academies.map((a) => {
                  const st = ACADEMY_STATUS[a.status] || String(a.status);
                  const branchCount = usage?.branchesPerAcademy?.[a.id];
                  return (
                    <div
                      key={a.id}
                      className={`coh-role-item ${a.id === selectedAcademyId ? 'selected' : ''}`}
                      onClick={() => setSelectedAcademyId(a.id)}
                    >
                      <div className="d-flex align-items-center justify-content-between gap-2 mb-1">
                        <span className="fw-semibold small text-dark text-truncate">{a.displayName || a.name}</span>
                        <SimpleStatusPill label={st} />
                      </div>
                      <div className="d-flex align-items-center justify-content-between small text-muted">
                        <code style={{ fontSize: '0.73rem' }}>{a.id.slice(0, 8)}</code>
                        {branchCount !== undefined && (
                          <span className="tabular-nums">{branchCount} branches</span>
                        )}
                      </div>
                    </div>
                  );
                })
              )}
            </div>
          </div>
        </div>

        {/* Right: Selected Academy, Administrators & Branches */}
        <div className="col-lg-8">
          {!selectedAcademy ? (
            <div className="coh-card p-5 text-center text-muted small">
              Select an Academy on the left or create a new one.
            </div>
          ) : (
            <div className="d-flex flex-column gap-3">
              {/* Academy Summary Card */}
              <div className="coh-card p-4">
                <div className="d-flex flex-wrap align-items-start justify-content-between gap-3 mb-3">
                  <div>
                    <div className="d-flex align-items-center gap-2 mb-1">
                      <h5 className="fw-bold mb-0">{selectedAcademy.displayName || selectedAcademy.name}</h5>
                      <SimpleStatusPill label={ACADEMY_STATUS[selectedAcademy.status] || String(selectedAcademy.status)} />
                    </div>
                    <div className="d-flex flex-wrap align-items-center gap-2 small text-muted">
                      <span>Academy ID:</span>
                      <CopyIdChip value={selectedAcademy.id} full />
                      <span>·</span>
                      <span>Created {formatUtc(selectedAcademy.createdAtUtc)}</span>
                    </div>
                  </div>
                  <div className="d-flex flex-wrap gap-2">
                    <button
                      type="button"
                      className="btn btn-light border btn-sm"
                      onClick={() =>
                        handleCopyLink(
                          `/academy/${selectedAcademy.id}/login`,
                          'Campus Sign-In Link',
                          selectedAcademy.displayName || selectedAcademy.name
                        )
                      }
                    >
                      <i className="bi bi-mortarboard me-1" /> Copy Campus Link
                    </button>
                    <button
                      type="button"
                      className="btn btn-light border btn-sm"
                      onClick={() =>
                        handleCopyLink(
                          `/console/login?context=academy&academyId=${selectedAcademy.id}`,
                          'Admin Console Link',
                          selectedAcademy.displayName || selectedAcademy.name
                        )
                      }
                    >
                      <i className="bi bi-shield-lock me-1" /> Copy Admin Link
                    </button>
                    <button
                      type="button"
                      className="btn btn-outline-primary btn-sm"
                      onClick={() => {
                        dispatch(setScopeIds({ academyId: selectedAcademy.id }));
                        dispatch(
                          pushToast({
                            variant: 'info',
                            title: 'Default Academy ID updated',
                            message: `Set ${selectedAcademy.displayName || selectedAcademy.name} as the active Academy ID for sign-in and policy checks.`,
                          })
                        );
                      }}
                    >
                      <i className="bi bi-check2-circle me-1" /> Set as Target Academy
                    </button>
                  </div>
                </div>

                <form onSubmit={handleRegisterDomain} className="pt-3 border-top">
                  <label className="form-label small fw-semibold mb-1">Register Academy Subdomain / Custom Hostname</label>
                  <div className="input-group input-group-sm" style={{ maxWidth: 460 }}>
                    <input
                      type="text"
                      className="form-control font-mono"
                      placeholder="e.g. academy.yourdomain.com"
                      value={domainHostname}
                      onChange={(e) => setDomainHostname(e.target.value)}
                    />
                    <button type="submit" className="btn btn-outline-secondary" disabled={submitting || !domainHostname.trim()}>
                      Add Domain
                    </button>
                  </div>
                </form>
              </div>

              {/* Academy Administrators Card */}
              <div className="coh-card">
                <div className="coh-card-header flex-wrap">
                  <div>
                    <span className="fw-semibold small">
                      <i className="bi bi-shield-check text-primary me-1" />
                      Academy Administrators ({academyAdmins.length})
                    </span>
                    <span className="small text-muted ms-2">
                      Full IAM &amp; LMS ownership (<code>academy_admin</code>)
                    </span>
                  </div>
                  <div className="d-flex gap-2">
                    <button
                      type="button"
                      className="btn btn-light border btn-sm"
                      onClick={() => loadAcademyAdmins(selectedAcademy.id)}
                      disabled={academyAdminsLoading}
                    >
                      <i className="bi bi-arrow-clockwise" />
                    </button>
                    <button
                      type="button"
                      className="btn btn-primary btn-sm"
                      onClick={() => setAdminModalOpen(true)}
                    >
                      <i className="bi bi-person-plus me-1" /> Add Academy Admin
                    </button>
                  </div>
                </div>

                <div className="table-responsive">
                  <table className="table coh-table mb-0">
                    <thead>
                      <tr>
                        <th>Administrator</th>
                        <th>Verification</th>
                        <th>Account Status</th>
                        <th>Assigned (UTC)</th>
                        <th className="text-end">Actions</th>
                      </tr>
                    </thead>
                    <tbody>
                      {academyAdminsLoading ? (
                        <tr>
                          <td colSpan="5" className="text-center py-4 text-muted small">
                            Loading administrators...
                          </td>
                        </tr>
                      ) : academyAdmins.length === 0 ? (
                        <tr>
                          <td colSpan="5" className="text-center py-4 text-muted small">
                            <div className="mb-2">No Academy Administrator has been bootstrapped yet.</div>
                            <button
                              type="button"
                              className="btn btn-outline-primary btn-sm"
                              onClick={() => setAdminModalOpen(true)}
                            >
                              <i className="bi bi-person-plus me-1" /> Provision First Academy Admin
                            </button>
                          </td>
                        </tr>
                      ) : (
                        academyAdmins.map((admin) => (
                          <tr
                            key={admin.accountId}
                            className={lastCreatedAdminId === admin.accountId ? 'coh-arise' : ''}
                          >
                            <td>
                              <div className="fw-semibold text-dark">{admin.displayName || admin.email}</div>
                              <div className="small text-muted">{admin.email}</div>
                            </td>
                            <td>
                              <SimpleStatusPill label={admin.emailConfirmed ? 'Confirmed' : 'Pending'} />
                            </td>
                            <td>
                              <SimpleStatusPill
                                label={ACADEMY_ACCOUNT_STATUS_LABELS[admin.accountStatus] || String(admin.accountStatus)}
                              />
                            </td>
                            <td className="small text-muted tabular-nums">{formatUtc(admin.assignedAtUtc)}</td>
                            <td className="text-end">
                              {!admin.emailConfirmed ? (
                                <button
                                  type="button"
                                  className="btn btn-outline-primary btn-sm"
                                  disabled={resendingEmail === admin.email}
                                  onClick={() =>
                                    handleResendVerification({
                                      targetContext: 'academy',
                                      academyId: selectedAcademy.id,
                                      email: admin.email,
                                    })
                                  }
                                >
                                  <i className="bi bi-envelope-arrow-up me-1" />
                                  {resendingEmail === admin.email ? 'Sending...' : 'Resend Email'}
                                </button>
                              ) : (
                                <span className="small text-success fw-medium">
                                  <i className="bi bi-check-circle me-1" /> Ready
                                </span>
                              )}
                            </td>
                          </tr>
                        ))
                      )}
                    </tbody>
                  </table>
                </div>
              </div>

              {/* Branches Card */}
              <div className="coh-card">
                <div className="coh-card-header flex-wrap">
                  <div>
                    <span className="fw-semibold small">Branches ({branches.length})</span>
                    {maxBranches !== null && (
                      <span className="small text-muted ms-2 tabular-nums">
                        Plan limit: {branches.length} / {maxBranches} ({remainingBranches} remaining)
                      </span>
                    )}
                  </div>
                  <button type="button" className="btn btn-primary btn-sm" onClick={() => setBranchModalOpen(true)}>
                    <i className="bi bi-diagram-2 me-1" /> Create Branch
                  </button>
                </div>

                <div className="table-responsive">
                  <table className="table coh-table mb-0">
                    <thead>
                      <tr>
                        <th>Branch Name</th>
                        <th>Code</th>
                        <th>Location</th>
                        <th>Branch ID</th>
                        <th>Status</th>
                      </tr>
                    </thead>
                    <tbody>
                      {branches.length === 0 ? (
                        <tr>
                          <td colSpan="5" className="text-center py-4 text-muted small">
                            No branches in this academy yet. Create your first branch above.
                          </td>
                        </tr>
                      ) : (
                        branches.map((b) => (
                          <tr key={b.id}>
                            <td className="fw-semibold">{b.name}</td>
                            <td><code className="small">{b.code || '—'}</code></td>
                            <td className="small text-muted">{b.location || '—'}</td>
                            <td><CopyIdChip value={b.id} /></td>
                            <td><SimpleStatusPill label={BRANCH_STATUS[b.status] || String(b.status)} /></td>
                          </tr>
                        ))
                      )}
                    </tbody>
                  </table>
                </div>
              </div>
            </div>
          )}
        </div>
      </div>

      {/* Create Academy Modal */}
      <AppModal
        open={academyModalOpen}
        title="Provision New Academy"
        subtitle="Creates the Academy, its isolated database registration, optional primary subdomain, and optional initial Academy Administrator."
        onClose={() => setAcademyModalOpen(false)}
      >
        <form onSubmit={handleCreateAcademy}>
          <div className="mb-3">
            <label className="form-label small fw-semibold">Internal Name</label>
            <input className="form-control form-control-sm" value={aName} onChange={(e) => setAName(e.target.value)} required placeholder="e.g. Cairo Tech Academy" />
          </div>
          <div className="mb-3">
            <label className="form-label small fw-semibold">Public Display Name</label>
            <input className="form-control form-control-sm" value={aDisplayName} onChange={(e) => setADisplayName(e.target.value)} placeholder="Defaults to internal name" />
          </div>
          <div className="mb-3">
            <label className="form-label small fw-semibold">Primary Hostname (optional)</label>
            <input className="form-control form-control-sm font-mono" value={aHostname} onChange={(e) => setAHostname(e.target.value)} placeholder="e.g. academy.yourdomain.com" />
          </div>
          <div className="mb-3">
            <label className="form-label small fw-semibold">Database Identifier (optional)</label>
            <input className="form-control form-control-sm font-mono" value={aDbId} onChange={(e) => setADbId(e.target.value)} placeholder="Auto-generated if left blank (e.g. cohesio_academy_cairo)" />
            <div className="form-text small">Maps to <code>AcademyDatabases:{'{academyId}'}</code> in API configuration.</div>
          </div>

          <div className="border-top pt-3 mt-3 mb-4">
            <div className="d-flex align-items-center justify-content-between mb-2">
              <span className="small fw-bold text-dark">
                <i className="bi bi-person-badge me-1 text-primary" /> Initial Academy Administrator
              </span>
              <span className="badge text-bg-light border small fw-normal">Optional</span>
            </div>
            <div className="mb-2">
              <label className="form-label small fw-semibold">Admin Email</label>
              <input
                type="email"
                className="form-control form-control-sm"
                value={aAdminEmail}
                onChange={(e) => setAAdminEmail(e.target.value)}
                placeholder="principal@academy.edu"
              />
            </div>
            {aAdminEmail.trim() && (
              <>
                <div className="mb-2">
                  <label className="form-label small fw-semibold">Admin Display Name</label>
                  <input
                    className="form-control form-control-sm"
                    value={aAdminName}
                    onChange={(e) => setAAdminName(e.target.value)}
                    required
                    placeholder="e.g. Dr. Karim El-Sayed"
                  />
                </div>
                <div className="mb-2">
                  <label className="form-label small fw-semibold">Initial Password</label>
                  <input
                    type="password"
                    className="form-control form-control-sm"
                    value={aAdminPassword}
                    onChange={(e) => setAAdminPassword(e.target.value)}
                    required
                    minLength={8}
                    placeholder="Initial password"
                  />
                  <div className="form-text small">{IDENTITY_CONTEXTS.academy.passwordHint}</div>
                </div>
                <div className="form-check form-switch mt-2">
                  <input
                    id="a-admin-confirm"
                    type="checkbox"
                    className="form-check-input"
                    checked={aAdminRequireEmail}
                    onChange={(e) => setAAdminRequireEmail(e.target.checked)}
                  />
                  <label htmlFor="a-admin-confirm" className="form-check-label small">
                    Require email confirmation before first sign-in
                  </label>
                </div>
              </>
            )}
          </div>

          <div className="d-flex justify-content-end gap-2">
            <button type="button" className="btn btn-light border btn-sm" onClick={() => setAcademyModalOpen(false)}>Cancel</button>
            <button type="submit" className="btn btn-primary btn-sm px-3" disabled={submitting || !aName.trim()}>
              {submitting ? 'Provisioning...' : 'Create Academy'}
            </button>
          </div>
        </form>
      </AppModal>

      {/* Add Academy Admin Modal */}
      <AppModal
        open={adminModalOpen}
        title="Add Academy Administrator"
        subtitle={`Seeds the protected academy_admin role (IAM + People + Catalog + Offerings + Learning) in ${selectedAcademy?.displayName || selectedAcademy?.name || 'Academy'}.`}
        onClose={() => setAdminModalOpen(false)}
      >
        <form onSubmit={handleBootstrapAcademyAdmin}>
          <div className="mb-3">
            <label className="form-label small fw-semibold">Admin Email</label>
            <input
              type="email"
              className="form-control form-control-sm"
              value={newAdminEmail}
              onChange={(e) => setNewAdminEmail(e.target.value)}
              required
              placeholder="principal@academy.edu"
            />
          </div>
          <div className="mb-3">
            <label className="form-label small fw-semibold">Display Name</label>
            <input
              className="form-control form-control-sm"
              value={newAdminName}
              onChange={(e) => setNewAdminName(e.target.value)}
              required
              placeholder="e.g. Dr. Karim El-Sayed"
            />
          </div>
          <div className="mb-3">
            <label className="form-label small fw-semibold">Initial Password</label>
            <input
              type="password"
              className="form-control form-control-sm"
              value={newAdminPassword}
              onChange={(e) => setNewAdminPassword(e.target.value)}
              required
              minLength={8}
              placeholder="Initial password"
            />
            <div className="form-text small">{IDENTITY_CONTEXTS.academy.passwordHint}</div>
          </div>
          <div className="form-check form-switch mb-4">
            <input
              id="new-admin-confirm"
              type="checkbox"
              className="form-check-input"
              checked={newAdminRequireEmail}
              onChange={(e) => setNewAdminRequireEmail(e.target.checked)}
            />
            <label htmlFor="new-admin-confirm" className="form-check-label small">
              Require email confirmation before first sign-in
            </label>
          </div>
          <div className="d-flex justify-content-end gap-2">
            <button type="button" className="btn btn-light border btn-sm" onClick={() => setAdminModalOpen(false)}>Cancel</button>
            <button type="submit" className="btn btn-primary btn-sm px-3" disabled={submitting || !newAdminEmail.trim()}>
              {submitting ? 'Provisioning...' : 'Provision Academy Admin'}
            </button>
          </div>
        </form>
      </AppModal>

      {/* Create Branch Modal */}
      <AppModal
        open={branchModalOpen}
        title="Create Branch"
        subtitle={`Inside ${selectedAcademy?.displayName || selectedAcademy?.name || 'Academy'}`}
        onClose={() => setBranchModalOpen(false)}
      >
        <form onSubmit={handleCreateBranch}>
          <div className="mb-3">
            <label className="form-label small fw-semibold">Branch Name</label>
            <input className="form-control form-control-sm" value={bName} onChange={(e) => setBName(e.target.value)} required placeholder="e.g. Alexandria Campus" />
          </div>
          <div className="mb-3">
            <label className="form-label small fw-semibold">Branch Code</label>
            <input className="form-control form-control-sm font-mono" value={bCode} onChange={(e) => setBCode(e.target.value)} placeholder="e.g. ALEX" />
          </div>
          <div className="mb-4">
            <label className="form-label small fw-semibold">Location</label>
            <input className="form-control form-control-sm" value={bLocation} onChange={(e) => setBLocation(e.target.value)} placeholder="e.g. Alexandria, Egypt / Hybrid" />
          </div>
          <div className="d-flex justify-content-end gap-2">
            <button type="button" className="btn btn-light border btn-sm" onClick={() => setBranchModalOpen(false)}>Cancel</button>
            <button type="submit" className="btn btn-primary btn-sm px-3" disabled={submitting || !bName.trim()}>
              {submitting ? 'Creating...' : 'Create Branch'}
            </button>
          </div>
        </form>
      </AppModal>
    </div>
  );
}
