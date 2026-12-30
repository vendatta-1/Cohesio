import React, { useCallback, useEffect, useState } from 'react';
import { useDispatch, useSelector } from 'react-redux';
import { iamApi } from '../api/iamApi';
import { extractApiError } from '../api/axiosClient';
import { pushToast } from '../features/ui/uiSlice';
import { setScopeIds } from '../features/auth/authSlice';
import CopyIdChip from '../components/common/CopyIdChip';
import AlertBanner from '../components/common/AlertBanner';
import AppModal from '../components/common/AppModal';
import { formatUtc } from '../utils/formatters';

const TENANT_STATUS = { 1: 'Active', 2: 'Suspended', 3: 'Archived' };
const ACADEMY_STATUS = { 0: 'Provisioning', 1: 'Active', 2: 'Suspended', 3: 'Archived' };
const BRANCH_STATUS = { 1: 'Active', 2: 'Suspended', 3: 'Archived' };

function SimpleStatusPill({ label }) {
  const cls =
    label === 'Active'
      ? 'coh-status-active'
      : label === 'Provisioning'
        ? 'coh-status-pending'
        : label === 'Suspended'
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

  // Tenant Academies & Branches state
  const [academies, setAcademies] = useState([]);
  const [selectedAcademyId, setSelectedAcademyId] = useState(null);
  const [branches, setBranches] = useState([]);
  const [usage, setUsage] = useState(null);
  const [academyModalOpen, setAcademyModalOpen] = useState(false);
  const [branchModalOpen, setBranchModalOpen] = useState(false);
  const [domainHostname, setDomainHostname] = useState('');

  // Create Academy form
  const [aName, setAName] = useState('');
  const [aDisplayName, setADisplayName] = useState('');
  const [aHostname, setAHostname] = useState('');
  const [aDbId, setADbId] = useState('');

  // Create Branch form
  const [bName, setBName] = useState('');
  const [bCode, setBCode] = useState('');
  const [bLocation, setBLocation] = useState('');

  const [loading, setLoading] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState(null);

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
    }
  }, [context, selectedAcademyId, loadBranches]);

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
      dispatch(
        pushToast({
          variant: 'success',
          title: 'Tenant created',
          message: `Organization '${tName.trim()}' (${String(res.data).slice(0, 8)}) is active.`,
        })
      );
      setTenantModalOpen(false);
      setTName('');
      setTLegalName('');
      await loadPlatformTenants();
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
      const createdId = res.data;
      dispatch(
        pushToast({
          variant: 'success',
          title: 'Academy provisioned',
          message: `Created '${aName.trim()}' with dedicated database registration.`,
        })
      );
      setAcademyModalOpen(false);
      setAName('');
      setADisplayName('');
      setAHostname('');
      setADbId('');
      setSelectedAcademyId(createdId);
      await loadTenantAcademies();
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
          Creating Academies, Branches, and custom domains requires signing into the <strong>Tenant IAM</strong> plane (or <strong>Platform IAM</strong> for Tenants).
        </p>
      </div>
    );
  }

  // PLATFORM VIEW: Tenants Directory
  if (context === 'platform') {
    return (
      <div>
        <div className="d-flex flex-wrap align-items-center justify-content-between gap-3 mb-4">
          <div>
            <h4 className="fw-bold mb-1">Customer Tenants</h4>
            <p className="text-muted small mb-0">
              Create customer organizations and control their Platform operational lifecycle.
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
                        </td>
                      </tr>
                    );
                  })
                )}
              </tbody>
            </table>
          </div>
        </div>

        <AppModal open={tenantModalOpen} title="Create Customer Tenant" onClose={() => setTenantModalOpen(false)}>
          <form onSubmit={handleCreateTenant}>
            <div className="mb-3">
              <label className="form-label small fw-semibold">Tenant Name</label>
              <input className="form-control form-control-sm" value={tName} onChange={(e) => setTName(e.target.value)} required placeholder="e.g. Nile Learning Group" />
            </div>
            <div className="mb-3">
              <label className="form-label small fw-semibold">Legal Name</label>
              <input className="form-control form-control-sm" value={tLegalName} onChange={(e) => setTLegalName(e.target.value)} placeholder="e.g. Nile Learning LLC" />
            </div>
            <div className="mb-4">
              <label className="form-label small fw-semibold">Organization Type</label>
              <input className="form-control form-control-sm" value={tOrgType} onChange={(e) => setTOrgType(e.target.value)} placeholder="Education, Corporate, K-12..." />
            </div>
            <div className="d-flex justify-content-end gap-2">
              <button type="button" className="btn btn-light border btn-sm" onClick={() => setTenantModalOpen(false)}>Cancel</button>
              <button type="submit" className="btn btn-primary btn-sm px-3" disabled={submitting || !tName.trim()}>
                {submitting ? 'Creating...' : 'Create Tenant'}
              </button>
            </div>
          </form>
        </AppModal>
      </div>
    );
  }

  // TENANT VIEW: Academies & Branches Studio
  const selectedAcademy = academies.find((a) => a.id === selectedAcademyId) || null;
  const maxBranches = usage?.maxBranchesPerAcademy ?? null;
  const remainingBranches = maxBranches !== null ? Math.max(0, maxBranches - branches.length) : null;

  return (
    <div>
      <div className="d-flex flex-wrap align-items-center justify-content-between gap-3 mb-4">
        <div>
          <h4 className="fw-bold mb-1">Academies & Branches</h4>
          <p className="text-muted small mb-0">
            Provision Academies with isolated database identifiers, register domains, and organize physical or online Branches.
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
            <div style={{ maxHeight: 560, overflowY: 'auto' }}>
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

        {/* Right: Selected Academy & Branches */}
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

                <form onSubmit={handleRegisterDomain} className="pt-3 border-top">
                  <label className="form-label small fw-semibold mb-1">Register Academy Subdomain / Custom Hostname</label>
                  <div className="input-group input-group-sm" style={{ maxWidth: 460 }}>
                    <input
                      type="text"
                      className="form-control font-mono"
                      placeholder="e.g. cairo.cohesio.local"
                      value={domainHostname}
                      onChange={(e) => setDomainHostname(e.target.value)}
                    />
                    <button type="submit" className="btn btn-outline-secondary" disabled={submitting || !domainHostname.trim()}>
                      Add Domain
                    </button>
                  </div>
                </form>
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
        subtitle="Creates the Academy, its isolated database registration, and optional primary subdomain."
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
            <input className="form-control form-control-sm font-mono" value={aHostname} onChange={(e) => setAHostname(e.target.value)} placeholder="e.g. cairo-tech.cohesio.local" />
          </div>
          <div className="mb-4">
            <label className="form-label small fw-semibold">Database Identifier (optional)</label>
            <input className="form-control form-control-sm font-mono" value={aDbId} onChange={(e) => setADbId(e.target.value)} placeholder="Auto-generated if left blank (e.g. cohesio_academy_cairo)" />
            <div className="form-text small">Maps to <code>AcademyDatabases:{'{academyId}'}</code> in API configuration.</div>
          </div>
          <div className="d-flex justify-content-end gap-2">
            <button type="button" className="btn btn-light border btn-sm" onClick={() => setAcademyModalOpen(false)}>Cancel</button>
            <button type="submit" className="btn btn-primary btn-sm px-3" disabled={submitting || !aName.trim()}>
              {submitting ? 'Creating...' : 'Create Academy'}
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
