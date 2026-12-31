import React, { useEffect, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { iamApi } from '../api/iamApi';
import { lmsApi } from '../api/lmsApi';
import { extractApiError } from '../api/axiosClient';
import { BILLING_INTERVAL } from '../constants/iamConstants';
import AlertBanner from '../components/common/AlertBanner';
import { SkeletonCards } from '../components/common/SkeletonLoader';

export default function HomePage() {
  const navigate = useNavigate();
  const [hostname, setHostname] = useState('');
  const [resolving, setResolving] = useState(false);
  const [error, setError] = useState(null);
  const [healthStatus, setHealthStatus] = useState('checking');
  const [plans, setPlans] = useState([]);
  const [plansLoading, setPlansLoading] = useState(true);

  useEffect(() => {
    iamApi
      .getHealth()
      .then(() => setHealthStatus('online'))
      .catch(() => setHealthStatus('offline'));

    iamApi
      .listPublicPlans()
      .then((res) => setPlans(Array.isArray(res.data) ? res.data : []))
      .catch(() => setPlans([]))
      .finally(() => setPlansLoading(false));
  }, []);

  const handleFindAcademy = async (e) => {
    e.preventDefault();
    if (!hostname.trim()) return;
    setResolving(true);
    setError(null);
    try {
      const res = await lmsApi.resolveAcademyByHostname(hostname.trim());
      navigate(`/academy/${res.data.academyId}/catalog`);
    } catch (err) {
      setError(extractApiError(err));
    } finally {
      setResolving(false);
    }
  };

  return (
    <div className="min-vh-100 d-flex flex-column" style={{ background: 'var(--coh-canvas)' }}>
      {/* Public Navigation Header */}
      <header className="coh-topbar">
        <Link to="/" className="d-flex align-items-center gap-2 text-decoration-none text-dark">
          <span className="coh-brand-mark">C</span>
          <span className="fw-bold coh-display fs-5">Cohesio</span>
        </Link>

        <div className="d-flex align-items-center gap-2 gap-sm-3">
          <Link to="/explore" className="btn btn-light border btn-sm d-none d-sm-inline-flex">
            <i className="bi bi-compass me-1" /> Explore Academies
          </Link>
          <a href="#pricing" className="btn btn-light border btn-sm d-none d-md-inline-flex">
            Pricing
          </a>
          <Link to="/console/login" className="btn btn-primary btn-sm px-3">
            Admin Console
          </Link>
        </div>
      </header>

      <main className="flex-grow-1">
        {/* Hero Section */}
        <section
          className="py-5 px-3"
          style={{
            background:
              'radial-gradient(circle at top left, rgba(79,70,229,0.08), transparent 45%), radial-gradient(circle at bottom right, rgba(13,148,136,0.09), transparent 45%)',
          }}
        >
          <div className="container" style={{ maxWidth: 1180 }}>
            <div className="coh-hero-band coh-page-enter p-4 p-md-5">
              <div className="position-relative" style={{ zIndex: 1 }}>
                <div
                  className="d-inline-flex align-items-center gap-2 px-3 py-1 rounded-pill mb-3 small"
                  style={{ background: 'rgba(255,255,255,0.12)', color: '#e2e8f0' }}
                >
                  <span className={`coh-pulse-dot ${healthStatus}`} />
                  <span>
                    {healthStatus === 'online'
                      ? 'Multi-Tenant Academic Cloud Operational'
                      : healthStatus === 'offline'
                        ? 'API Unreachable'
                        : 'Checking system status...'}
                  </span>
                </div>

                <h1 className="display-6 fw-bold text-white coh-display mb-3" style={{ maxWidth: 740 }}>
                  Launch isolated, white-label learning academies with enterprise governance.
                </h1>
                <p className="mb-4" style={{ color: '#cbd5e1', maxWidth: 660 }}>
                  Cohesio separates Platform governance, Tenant billing &amp; academies, and white-label
                  student &amp; instructor campuses — complete with course authoring, cohorts, live schedules,
                  and scoped RBAC.
                </p>

                <form onSubmit={handleFindAcademy} className="d-flex flex-wrap gap-2 mb-3" style={{ maxWidth: 540 }}>
                  <input
                    type="text"
                    className="form-control flex-grow-1"
                    placeholder="Find your academy by domain (e.g. academy.yourdomain.com)"
                    value={hostname}
                    onChange={(e) => setHostname(e.target.value)}
                  />
                  <button type="submit" className="btn btn-teal px-4" disabled={resolving}>
                    {resolving ? 'Finding...' : 'Open Academy'}
                  </button>
                </form>

                {error && (
                  <div style={{ maxWidth: 540 }}>
                    <AlertBanner error={error} onDismiss={() => setError(null)} />
                  </div>
                )}
              </div>
            </div>
          </div>
        </section>

        {/* Architecture Capabilities */}
        <section className="py-5 px-3">
          <div className="container" style={{ maxWidth: 1180 }}>
            <div className="text-center mb-4">
              <h2 className="h4 fw-bold coh-display">Built for real multi-tenant academies</h2>
              <p className="small text-muted mb-0">
                Students and instructors get a focused campus experience while operators control every tenant securely.
              </p>
            </div>
            <div className="row g-3 coh-stagger">
              <div className="col-md-4">
                <div className="coh-card p-4 h-100">
                  <div className="coh-module-badge indigo mb-3">
                    <i className="bi bi-shield-lock" />
                  </div>
                  <h3 className="h6 fw-bold mb-2">Three Isolated Identity Planes</h3>
                  <p className="small text-muted mb-0">
                    Strict JWT separation for Platform, Tenant, and Academy contexts with rotating HttpOnly refresh cookies and instant revocation.
                  </p>
                </div>
              </div>
              <div className="col-md-4">
                <div className="coh-card p-4 h-100">
                  <div className="coh-module-badge teal mb-3">
                    <i className="bi bi-mortarboard" />
                  </div>
                  <h3 className="h6 fw-bold mb-2">White-Label Campus &amp; LMS</h3>
                  <p className="small text-muted mb-0">
                    Custom-domain academy catalogs, versioned course studios, branch offerings, cohorts, live schedules, and progress tracking.
                  </p>
                </div>
              </div>
              <div className="col-md-4">
                <div className="coh-card p-4 h-100">
                  <div className="coh-module-badge amber mb-3">
                    <i className="bi bi-credit-card" />
                  </div>
                  <h3 className="h6 fw-bold mb-2">Commercial Plans &amp; Quotas</h3>
                  <p className="small text-muted mb-0">
                    Versioned SaaS subscriptions with real-time enforcement for academies, branches, and active user limits.
                  </p>
                </div>
              </div>
            </div>
          </div>
        </section>

        {/* Live Pricing Plans */}
        <section id="pricing" className="py-5 px-3 border-top bg-white">
          <div className="container" style={{ maxWidth: 1180 }}>
            <div className="text-center mb-4">
              <h2 className="h4 fw-bold coh-display">Subscription Plans</h2>
              <p className="small text-muted mb-0">Live commercial plans published from the Cohesio Billing module.</p>
            </div>
            {plansLoading ? (
              <SkeletonCards count={3} />
            ) : plans.length === 0 ? (
              <div className="coh-card p-4 text-center text-muted small">
                No public plans have been published yet.
              </div>
            ) : (
              <div className="row g-3 justify-content-center coh-stagger">
                {plans.map((p) => {
                  const v = p.currentVersion || p.latestVersion || p;
                  return (
                    <div key={p.id || p.code} className="col-md-6 col-lg-4">
                      <div className="coh-card p-4 h-100 d-flex flex-column">
                        <div className="d-flex justify-content-between align-items-center mb-2">
                          <span className="fw-bold">{p.name}</span>
                          <span className="badge text-bg-light border">{p.code}</span>
                        </div>
                        {p.description && <p className="small text-muted mb-3">{p.description}</p>}
                        <div className="mb-3">
                          <span className="h3 fw-bold tabular-nums">{v.price ?? 0}</span>{' '}
                          <span className="small text-muted">
                            {v.currency || 'USD'} / {BILLING_INTERVAL[v.billingInterval] || 'month'}
                          </span>
                        </div>
                        <ul className="list-unstyled small text-secondary d-flex flex-column gap-2 flex-grow-1 mb-4">
                          <li><i className="bi bi-check2 text-success me-2" />Up to {v.maxAcademies ?? '—'} academies</li>
                          <li><i className="bi bi-check2 text-success me-2" />Up to {v.maxBranchesPerAcademy ?? '—'} branches per academy</li>
                          <li><i className="bi bi-check2 text-success me-2" />Up to {v.maxUsers ?? '—'} users per academy</li>
                        </ul>
                        <Link to="/console/login?context=tenant" className="btn btn-outline-primary btn-sm w-100">
                          Manage in Console
                        </Link>
                      </div>
                    </div>
                  );
                })}
              </div>
            )}
          </div>
        </section>
      </main>

      <footer className="py-4 px-3 border-top text-center small text-muted">
        Cohesio · Multi-Tenant SaaS Learning Management Platform
      </footer>
    </div>
  );
}
