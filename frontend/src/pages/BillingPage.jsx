import React, { useCallback, useEffect, useState } from 'react';
import { useDispatch, useSelector } from 'react-redux';
import { iamApi } from '../api/iamApi';
import { extractApiError } from '../api/axiosClient';
import { pushToast } from '../features/ui/uiSlice';
import CopyIdChip from '../components/common/CopyIdChip';
import AlertBanner from '../components/common/AlertBanner';
import AppModal from '../components/common/AppModal';
import { formatUtc } from '../utils/formatters';

const SUB_STATUS = { 1: 'Trialing', 2: 'Active', 3: 'PastDue', 4: 'Cancelled', 5: 'Expired' };
const INV_STATUS = { 1: 'Unpaid', 2: 'Paid', 3: 'Voided' };
const INTERVAL_LABEL = { 1: 'Monthly', 2: 'Yearly' };

function QuotaBar({ label, used, max, subtext }) {
  const pct = max && max > 0 ? Math.min(100, Math.round((used / max) * 100)) : 0;
  const remaining = max != null ? Math.max(0, max - used) : null;
  const barClass = pct >= 90 ? 'bg-danger' : pct >= 70 ? 'bg-warning' : 'bg-primary';
  return (
    <div className="coh-kpi-card h-100">
      <div className="d-flex align-items-center justify-content-between mb-1">
        <span className="coh-kpi-label">{label}</span>
        {remaining !== null && (
          <span className="small fw-semibold text-success tabular-nums">{remaining} remaining</span>
        )}
      </div>
      <div className="coh-kpi-value tabular-nums">
        {used} <span className="fs-6 fw-normal text-muted">/ {max ?? '∞'}</span>
      </div>
      <div className="progress mt-2" style={{ height: 6 }}>
        <div className={`progress-bar ${barClass}`} style={{ width: `${pct}%` }} />
      </div>
      {subtext && <div className="small text-muted mt-2">{subtext}</div>}
    </div>
  );
}

export default function BillingPage() {
  const dispatch = useDispatch();
  const { context } = useSelector((s) => s.auth);

  const [plans, setPlans] = useState([]);
  const [usage, setUsage] = useState(null);
  const [invoices, setInvoices] = useState([]);
  const [loading, setLoading] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState(null);

  // Platform Create Plan modal
  const [planModalOpen, setPlanModalOpen] = useState(false);
  const [pCode, setPCode] = useState('');
  const [pName, setPName] = useState('');
  const [pDesc, setPDesc] = useState('');
  const [pPrice, setPPrice] = useState('99');
  const [pCurrency, setPCurrency] = useState('USD');
  const [pInterval, setPInterval] = useState(1);
  const [pMaxAcademies, setPMaxAcademies] = useState('10');
  const [pMaxBranches, setPMaxBranches] = useState('15');
  const [pMaxUsers, setPMaxUsers] = useState('1000');

  // Platform Publish New Version modal
  const [versionPlan, setVersionPlan] = useState(null);
  const [vPrice, setVPrice] = useState('99');
  const [vCurrency, setVCurrency] = useState('USD');
  const [vInterval, setVInterval] = useState(1);
  const [vMaxAcademies, setVMaxAcademies] = useState('10');
  const [vMaxBranches, setVMaxBranches] = useState('15');
  const [vMaxUsers, setVMaxUsers] = useState('1000');

  // Record Payment modal
  const [payInvoice, setPayInvoice] = useState(null);
  const [payProvider, setPayProvider] = useState('Manual');
  const [payRef, setPayRef] = useState('');

  const loadData = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const plansRes = await iamApi.listPublicPlans();
      setPlans(Array.isArray(plansRes.data) ? plansRes.data : []);

      if (context === 'tenant') {
        const [usageRes, invRes] = await Promise.all([
          iamApi.getTenantBillingUsage(),
          iamApi.listTenantInvoices(),
        ]);
        setUsage(usageRes.data);
        setInvoices(Array.isArray(invRes.data) ? invRes.data : []);
      }
    } catch (err) {
      setError(extractApiError(err));
    } finally {
      setLoading(false);
    }
  }, [context]);

  useEffect(() => {
    loadData();
  }, [loadData]);

  const handleCreatePlan = async (e) => {
    e.preventDefault();
    setSubmitting(true);
    setError(null);
    try {
      await iamApi.createBillingPlan({
        code: pCode.trim(),
        name: pName.trim(),
        description: pDesc.trim(),
        price: pPrice,
        currency: pCurrency,
        billingInterval: pInterval,
        maxAcademies: pMaxAcademies,
        maxBranchesPerAcademy: pMaxBranches,
        maxUsers: pMaxUsers,
      });
      dispatch(
        pushToast({
          variant: 'success',
          title: 'Plan published',
          message: `Commercial plan '${pName.trim()}' is now available to Tenants.`,
        })
      );
      setPlanModalOpen(false);
      setPCode('');
      setPName('');
      setPDesc('');
      await loadData();
    } catch (err) {
      setError(extractApiError(err));
    } finally {
      setSubmitting(false);
    }
  };

  const handlePublishVersion = async (e) => {
    e.preventDefault();
    if (!versionPlan) return;
    setSubmitting(true);
    setError(null);
    try {
      await iamApi.publishPlanVersion({
        planId: versionPlan.id,
        price: vPrice,
        currency: vCurrency,
        billingInterval: vInterval,
        maxAcademies: vMaxAcademies,
        maxBranchesPerAcademy: vMaxBranches,
        maxUsers: vMaxUsers,
      });
      dispatch(
        pushToast({
          variant: 'success',
          title: 'New plan version published',
          message: `Updated pricing & quotas for '${versionPlan.name}'.`,
        })
      );
      setVersionPlan(null);
      await loadData();
    } catch (err) {
      setError(extractApiError(err));
    } finally {
      setSubmitting(false);
    }
  };

  const handleSubscribe = async (planVersionId, startAsTrial = false) => {
    setSubmitting(true);
    setError(null);
    try {
      await iamApi.subscribeTenant({ planVersionId, startAsTrial });
      dispatch(
        pushToast({
          variant: 'success',
          title: 'Subscription updated',
          message: 'Your active plan limits and seat quotas were updated immediately.',
        })
      );
      await loadData();
    } catch (err) {
      setError(extractApiError(err));
    } finally {
      setSubmitting(false);
    }
  };

  const handleRecordPayment = async (e) => {
    e.preventDefault();
    if (!payInvoice) return;
    setSubmitting(true);
    setError(null);
    try {
      await iamApi.recordPayment({
        billingRecordId: payInvoice.id,
        provider: payProvider,
        providerReference: payRef.trim(),
      });
      dispatch(
        pushToast({
          variant: 'success',
          title: 'Payment recorded',
          message: `Invoice ${payInvoice.id.slice(0, 8)} marked as Paid.`,
        })
      );
      setPayInvoice(null);
      setPayRef('');
      await loadData();
    } catch (err) {
      setError(extractApiError(err));
    } finally {
      setSubmitting(false);
    }
  };

  if (context === 'academy') {
    return (
      <div className="coh-card p-5 text-center">
        <i className="bi bi-credit-card fs-1 text-muted d-block mb-2" />
        <h5 className="fw-bold">Billing is Managed at the Tenant Level</h5>
        <p className="small text-muted mb-0">
          Commercial subscriptions, seat quotas, and invoices belong to the owning <strong>Tenant</strong> organization. Sign into <strong>Tenant IAM</strong> to manage billing.
        </p>
      </div>
    );
  }

  return (
    <div>
      <div className="d-flex flex-wrap align-items-center justify-content-between gap-3 mb-4">
        <div>
          <h4 className="fw-bold mb-1">
            {context === 'platform' ? 'Commercial Plans & Pricing' : 'Billing, Quotas & Remaining Seats'}
          </h4>
          <p className="text-muted small mb-0">
            {context === 'platform'
              ? 'Define subscription tiers and enforce Academy, Branch, and User account quotas.'
              : 'Monitor remaining Academies, Branches, and User seats, switch plans, and settle invoices.'}
          </p>
        </div>
        <div className="d-flex gap-2">
          <button type="button" className="btn btn-light border btn-sm" onClick={loadData} disabled={loading}>
            <i className="bi bi-arrow-clockwise me-1" /> Refresh
          </button>
          {context === 'platform' && (
            <button type="button" className="btn btn-primary btn-sm px-3" onClick={() => setPlanModalOpen(true)}>
              <i className="bi bi-plus-lg me-1" /> Create Plan
            </button>
          )}
        </div>
      </div>

      {error && <AlertBanner error={error} onDismiss={() => setError(null)} />}

      {/* TENANT LIVE QUOTA & SEATS DASHBOARD */}
      {context === 'tenant' && usage && (
        <div className="mb-4">
          <div className="coh-card p-3 px-4 mb-3 d-flex flex-wrap align-items-center justify-content-between gap-3">
            <div>
              <div className="small text-muted text-uppercase fw-semibold" style={{ fontSize: '0.72rem' }}>
                Active Subscription Plan
              </div>
              <div className="d-flex align-items-center gap-2 mt-1">
                <span className="fw-bold fs-5">{usage.planName || 'No Active Subscription'}</span>
                {usage.subscriptionStatus && (
                  <span className="coh-status-pill coh-status-active">
                    <span className="coh-status-dot" />
                    {SUB_STATUS[usage.subscriptionStatus] || usage.subscriptionStatus}
                  </span>
                )}
              </div>
            </div>
            <div className="text-end small">
              {usage.price != null && (
                <div className="fw-bold fs-5 tabular-nums">
                  {usage.currency} {usage.price}
                  <span className="fw-normal text-muted small">
                    {' '}
                    / {INTERVAL_LABEL[usage.billingInterval] || 'period'}
                  </span>
                </div>
              )}
              {usage.currentPeriodEndUtc && (
                <div className="text-muted">Renews {formatUtc(usage.currentPeriodEndUtc)}</div>
              )}
            </div>
          </div>

          <div className="row g-3">
            <div className="col-md-4">
              <QuotaBar
                label="Accounts / Seats Used"
                used={usage.usedAccounts}
                max={usage.maxUsers}
                subtext={`${usage.tenantAccountsCount} Tenant IAM + ${usage.academyAccountsCount} Academy IAM accounts`}
              />
            </div>
            <div className="col-md-4">
              <QuotaBar
                label="Academies Used"
                used={usage.usedAcademies}
                max={usage.maxAcademies}
                subtext="Provisioned non-archived academies"
              />
            </div>
            <div className="col-md-4">
              <div className="coh-kpi-card h-100">
                <div className="coh-kpi-label">Branches Managed</div>
                <div className="coh-kpi-value tabular-nums">{usage.totalBranches}</div>
                <div className="small text-muted mt-2">
                  Up to <strong>{usage.maxBranchesPerAcademy ?? '∞'}</strong> branches allowed per Academy
                </div>
              </div>
            </div>
          </div>
        </div>
      )}

      {/* PLANS CATALOG */}
      <div className="coh-card mb-4">
        <div className="coh-card-header">
          <span className="fw-semibold small">Available Subscription Plans ({plans.length})</span>
        </div>
        <div className="p-4">
          {plans.length === 0 ? (
            <div className="text-center text-muted small py-3">No commercial plans published yet.</div>
          ) : (
            <div className="row g-3">
              {plans.map((p) => {
                const isCurrent = usage?.planVersionId && usage.planVersionId === p.currentPlanVersionId;
                return (
                  <div key={p.id} className="col-md-4">
                    <div className={`border rounded-3 p-3 h-100 d-flex flex-column justify-content-between ${isCurrent ? 'border-primary bg-primary bg-opacity-10' : 'bg-white'}`}>
                      <div>
                        <div className="d-flex align-items-center justify-content-between mb-1">
                          <span className="fw-bold">{p.name}</span>
                          {isCurrent && <span className="badge text-bg-primary">Current</span>}
                        </div>
                        <code className="small text-muted">{p.code}</code>
                        {p.description && <p className="small text-secondary mt-2 mb-3">{p.description}</p>}

                        <div className="fs-4 fw-bold tabular-nums mb-3">
                          {p.currency || 'USD'} {p.price ?? 0}
                          <span className="small fw-normal text-muted">
                            /{INTERVAL_LABEL[p.billingInterval] || 'mo'}
                          </span>
                        </div>

                        <ul className="list-unstyled small text-secondary mb-3 d-flex flex-column gap-1">
                          <li><i className="bi bi-check2 text-success me-2" />Up to <strong>{p.maxAcademies}</strong> Academies</li>
                          <li><i className="bi bi-check2 text-success me-2" />Up to <strong>{p.maxBranchesPerAcademy}</strong> Branches / Academy</li>
                          <li><i className="bi bi-check2 text-success me-2" />Up to <strong>{p.maxUsers}</strong> User Accounts</li>
                        </ul>
                      </div>

                      {context === 'platform' && (
                        <button
                          type="button"
                          className="btn btn-outline-primary btn-sm w-100"
                          onClick={() => {
                            setVersionPlan(p);
                            setVPrice(String(p.price ?? 0));
                            setVCurrency(p.currency || 'USD');
                            setVInterval(p.billingInterval || 1);
                            setVMaxAcademies(String(p.maxAcademies ?? 10));
                            setVMaxBranches(String(p.maxBranchesPerAcademy ?? 15));
                            setVMaxUsers(String(p.maxUsers ?? 1000));
                          }}
                        >
                          <i className="bi bi-arrow-up-circle me-1" /> Publish New Version
                        </button>
                      )}
                      {context === 'tenant' && p.currentPlanVersionId && (
                        <button
                          type="button"
                          className={`btn btn-sm w-100 ${isCurrent ? 'btn-outline-secondary' : 'btn-primary'}`}
                          disabled={submitting || isCurrent}
                          onClick={() => handleSubscribe(p.currentPlanVersionId, false)}
                        >
                          {isCurrent ? 'Active Plan' : 'Switch to This Plan'}
                        </button>
                      )}
                    </div>
                  </div>
                );
              })}
            </div>
          )}
        </div>
      </div>

      {/* TENANT INVOICES TABLE */}
      {context === 'tenant' && (
        <div className="coh-card">
          <div className="coh-card-header">
            <span className="fw-semibold small">Billing Invoices ({invoices.length})</span>
          </div>
          <div className="table-responsive">
            <table className="table coh-table mb-0">
              <thead>
                <tr>
                  <th>Invoice ID</th>
                  <th>Amount</th>
                  <th>Status</th>
                  <th>Issued (UTC)</th>
                  <th>Due / Settled</th>
                  <th className="text-end">Action</th>
                </tr>
              </thead>
              <tbody>
                {invoices.length === 0 ? (
                  <tr>
                    <td colSpan="6" className="text-center py-4 text-muted small">
                      No invoices generated yet. Subscribing to or switching plans generates an invoice automatically.
                    </td>
                  </tr>
                ) : (
                  invoices.map((inv) => {
                    const st = INV_STATUS[inv.status] || String(inv.status);
                    return (
                      <tr key={inv.id}>
                        <td><CopyIdChip value={inv.id} /></td>
                        <td className="fw-semibold tabular-nums">{inv.currency} {inv.amount}</td>
                        <td>
                          <span className={`coh-status-pill ${st === 'Paid' ? 'coh-status-active' : st === 'Unpaid' ? 'coh-status-pending' : 'coh-status-inactive'}`}>
                            <span className="coh-status-dot" />
                            {st}
                          </span>
                        </td>
                        <td className="small text-muted tabular-nums">{formatUtc(inv.issuedAtUtc)}</td>
                        <td className="small text-muted tabular-nums">
                          {inv.settledAtUtc ? `Paid ${formatUtc(inv.settledAtUtc)}` : `Due ${formatUtc(inv.dueAtUtc)}`}
                        </td>
                        <td className="text-end">
                          {st === 'Unpaid' && (
                            <button type="button" className="btn btn-outline-success btn-sm" onClick={() => setPayInvoice(inv)}>
                              Record Payment
                            </button>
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
      )}

      {/* Create Plan Modal (Platform) */}
      <AppModal open={planModalOpen} title="Create Commercial Plan" onClose={() => setPlanModalOpen(false)}>
        <form onSubmit={handleCreatePlan}>
          <div className="row g-2 mb-3">
            <div className="col-6">
              <label className="form-label small fw-semibold">Code</label>
              <input className="form-control form-control-sm font-mono" value={pCode} onChange={(e) => setPCode(e.target.value)} required placeholder="e.g. enterprise" />
            </div>
            <div className="col-6">
              <label className="form-label small fw-semibold">Plan Name</label>
              <input className="form-control form-control-sm" value={pName} onChange={(e) => setPName(e.target.value)} required placeholder="e.g. Enterprise" />
            </div>
          </div>
          <div className="mb-3">
            <label className="form-label small fw-semibold">Description</label>
            <input className="form-control form-control-sm" value={pDesc} onChange={(e) => setPDesc(e.target.value)} placeholder="Multi-academy enterprise tier" />
          </div>
          <div className="row g-2 mb-3">
            <div className="col-4">
              <label className="form-label small fw-semibold">Price</label>
              <input type="number" step="0.01" className="form-control form-control-sm" value={pPrice} onChange={(e) => setPPrice(e.target.value)} required />
            </div>
            <div className="col-4">
              <label className="form-label small fw-semibold">Currency</label>
              <input className="form-control form-control-sm font-mono" value={pCurrency} onChange={(e) => setPCurrency(e.target.value)} required />
            </div>
            <div className="col-4">
              <label className="form-label small fw-semibold">Interval</label>
              <select className="form-select form-select-sm" value={pInterval} onChange={(e) => setPInterval(Number(e.target.value))}>
                <option value={1}>Monthly</option>
                <option value={2}>Yearly</option>
              </select>
            </div>
          </div>
          <div className="row g-2 mb-4">
            <div className="col-4">
              <label className="form-label small fw-semibold">Max Academies</label>
              <input type="number" min="1" className="form-control form-control-sm" value={pMaxAcademies} onChange={(e) => setPMaxAcademies(e.target.value)} required />
            </div>
            <div className="col-4">
              <label className="form-label small fw-semibold">Max Branches</label>
              <input type="number" min="1" className="form-control form-control-sm" value={pMaxBranches} onChange={(e) => setPMaxBranches(e.target.value)} required />
            </div>
            <div className="col-4">
              <label className="form-label small fw-semibold">Max Users</label>
              <input type="number" min="1" className="form-control form-control-sm" value={pMaxUsers} onChange={(e) => setPMaxUsers(e.target.value)} required />
            </div>
          </div>
          <div className="d-flex justify-content-end gap-2">
            <button type="button" className="btn btn-light border btn-sm" onClick={() => setPlanModalOpen(false)}>Cancel</button>
            <button type="submit" className="btn btn-primary btn-sm px-3" disabled={submitting}>
              {submitting ? 'Publishing...' : 'Create & Publish Plan'}
            </button>
          </div>
        </form>
      </AppModal>

      {/* Record Payment Modal */}
      <AppModal
        open={Boolean(versionPlan)}
        title={`Publish New Version — ${versionPlan?.name || ''}`}
        subtitle="Creates an immutable new commercial version and supersedes the current one."
        onClose={() => setVersionPlan(null)}
      >
        <form onSubmit={handlePublishVersion}>
          <div className="row g-2 mb-3">
            <div className="col-4">
              <label className="form-label small fw-semibold">Price</label>
              <input type="number" step="0.01" className="form-control form-control-sm" value={vPrice} onChange={(e) => setVPrice(e.target.value)} required />
            </div>
            <div className="col-4">
              <label className="form-label small fw-semibold">Currency</label>
              <input className="form-control form-control-sm font-mono" value={vCurrency} onChange={(e) => setVCurrency(e.target.value)} required />
            </div>
            <div className="col-4">
              <label className="form-label small fw-semibold">Interval</label>
              <select className="form-select form-select-sm" value={vInterval} onChange={(e) => setVInterval(Number(e.target.value))}>
                <option value={1}>Monthly</option>
                <option value={2}>Yearly</option>
              </select>
            </div>
          </div>
          <div className="row g-2 mb-4">
            <div className="col-4">
              <label className="form-label small fw-semibold">Max Academies</label>
              <input type="number" min="1" className="form-control form-control-sm" value={vMaxAcademies} onChange={(e) => setVMaxAcademies(e.target.value)} required />
            </div>
            <div className="col-4">
              <label className="form-label small fw-semibold">Max Branches</label>
              <input type="number" min="1" className="form-control form-control-sm" value={vMaxBranches} onChange={(e) => setVMaxBranches(e.target.value)} required />
            </div>
            <div className="col-4">
              <label className="form-label small fw-semibold">Max Users</label>
              <input type="number" min="1" className="form-control form-control-sm" value={vMaxUsers} onChange={(e) => setVMaxUsers(e.target.value)} required />
            </div>
          </div>
          <div className="d-flex justify-content-end gap-2">
            <button type="button" className="btn btn-light border btn-sm" onClick={() => setVersionPlan(null)}>Cancel</button>
            <button type="submit" className="btn btn-primary btn-sm px-3" disabled={submitting}>
              {submitting ? 'Publishing...' : 'Publish Version'}
            </button>
          </div>
        </form>
      </AppModal>

      <AppModal open={Boolean(payInvoice)} title="Record Invoice Payment" size="sm" onClose={() => setPayInvoice(null)}>
        <form onSubmit={handleRecordPayment}>
          <div className="mb-3 small text-muted">
            Settling invoice <strong>{payInvoice?.id?.slice(0, 8)}</strong> for{' '}
            <strong>{payInvoice?.currency} {payInvoice?.amount}</strong>.
          </div>
          <div className="mb-3">
            <label className="form-label small fw-semibold">Provider</label>
            <select className="form-select form-select-sm" value={payProvider} onChange={(e) => setPayProvider(e.target.value)}>
              <option value="Manual">Manual / Wire Transfer</option>
              <option value="Stripe">Stripe</option>
              <option value="Paymob">Paymob</option>
            </select>
          </div>
          <div className="mb-4">
            <label className="form-label small fw-semibold">External Reference (optional)</label>
            <input className="form-control form-control-sm font-mono" value={payRef} onChange={(e) => setPayRef(e.target.value)} placeholder="e.g. TXN-2026-001" />
          </div>
          <div className="d-flex justify-content-end gap-2">
            <button type="button" className="btn btn-light border btn-sm" onClick={() => setPayInvoice(null)}>Cancel</button>
            <button type="submit" className="btn btn-success btn-sm px-3" disabled={submitting}>
              {submitting ? 'Recording...' : 'Mark Paid'}
            </button>
          </div>
        </form>
      </AppModal>
    </div>
  );
}
