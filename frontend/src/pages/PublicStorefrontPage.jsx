import React, { useEffect, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { lmsApi } from '../api/lmsApi';
import { extractApiError } from '../api/axiosClient';
import { COURSE_DIFFICULTY, OFFERING_DELIVERY_MODE } from '../constants/iamConstants';
import { getAcademyInitials } from '../utils/portalAccess';
import AlertBanner from '../components/common/AlertBanner';
import DetailDrawer from '../components/common/DetailDrawer';
import EmptyState from '../components/common/EmptyState';
import { SkeletonCards } from '../components/common/SkeletonLoader';
import { formatUtc } from '../utils/formatters';

export default function PublicStorefrontPage() {
  const { academyId: paramAcademyId } = useParams();
  const navigate = useNavigate();

  const [hostnameInput, setHostnameInput] = useState('');
  const [academyId, setAcademyId] = useState(paramAcademyId || '');
  const [academyInfo, setAcademyInfo] = useState(null);
  const [courses, setCourses] = useState([]);
  const [offerings, setOfferings] = useState([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState(null);
  const [syllabusDetail, setSyllabusDetail] = useState(null);
  const [search, setSearch] = useState('');

  const loadStorefront = async (targetAcademyId) => {
    if (!targetAcademyId) return;
    setLoading(true);
    setError(null);
    try {
      const [pRes, cRes, oRes] = await Promise.all([
        lmsApi.getPublicAcademyProfile(targetAcademyId).catch(() => ({ data: null })),
        lmsApi.listPublicCourses(targetAcademyId),
        lmsApi.listPublicOfferings(targetAcademyId),
      ]);
      if (pRes.data) setAcademyInfo(pRes.data);
      setCourses(Array.isArray(cRes.data) ? cRes.data : []);
      setOfferings(Array.isArray(oRes.data) ? oRes.data : []);
    } catch (err) {
      setError(extractApiError(err));
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    if (paramAcademyId) {
      setAcademyId(paramAcademyId);
      loadStorefront(paramAcademyId);
    }
  }, [paramAcademyId]);

  const handleResolveHostname = async (e) => {
    e.preventDefault();
    if (!hostnameInput.trim()) return;
    setLoading(true);
    setError(null);
    try {
      const res = await lmsApi.resolveAcademyByHostname(hostnameInput.trim());
      setAcademyInfo(res.data);
      setAcademyId(res.data.academyId);
      navigate(`/academy/${res.data.academyId}/catalog`, { replace: true });
    } catch (err) {
      setError(extractApiError(err));
      setLoading(false);
    }
  };

  const openCourseSyllabus = async (slug) => {
    setError(null);
    try {
      const res = await lmsApi.getPublicCourseDetail(academyId, slug);
      setSyllabusDetail(res.data);
    } catch (err) {
      setError(extractApiError(err));
    }
  };

  const filteredCourses = courses.filter((c) => {
    const q = search.trim().toLowerCase();
    if (!q) return true;
    return `${c.title || ''} ${c.summary || ''} ${c.slug || ''}`.toLowerCase().includes(q);
  });

  const displayName = academyInfo?.displayName || academyInfo?.name || 'Academy Course Directory';

  return (
    <div className="min-vh-100 d-flex flex-column" style={{ background: 'var(--coh-canvas)' }}>
      {/* Top Navbar */}
      <nav className="coh-topbar">
        <Link
          to={academyId ? `/academy/${academyId}/catalog` : '/explore'}
          className="d-flex align-items-center gap-2 text-decoration-none text-dark min-w-0"
        >
          <span
            className="coh-brand-mark flex-shrink-0"
            style={academyInfo ? { background: 'linear-gradient(135deg, #0f766e, #0d9488)' } : undefined}
          >
            {academyInfo ? getAcademyInitials(displayName) : 'C'}
          </span>
          <span className="fw-bold coh-display fs-5 text-truncate">{displayName}</span>
        </Link>
        {academyId ? (
          <div className="d-flex align-items-center gap-2 flex-shrink-0">
            <Link to={`/academy/${academyId}/login`} className="btn btn-light border btn-sm px-3">
              Sign In
            </Link>
            <Link to={`/academy/${academyId}/register`} className="btn btn-teal btn-sm px-3">
              Join as Student
            </Link>
          </div>
        ) : (
          <Link to="/console/login" className="btn btn-primary btn-sm px-3 flex-shrink-0">
            Admin Console
          </Link>
        )}
      </nav>

      <main className="coh-content flex-grow-1 w-100 mx-auto coh-page-enter" style={{ maxWidth: 1320 }}>
        {/* Hero Search / Storefront Header */}
        <div
          className="coh-hero-band mb-4"
          style={academyInfo ? { background: 'linear-gradient(135deg, #0f172a 0%, #134e4a 60%, #0f766e 100%)' } : undefined}
        >
          <div className="position-relative" style={{ zIndex: 1 }}>
            <h1 className="h3 fw-bold text-white mb-2 coh-display">
              {academyInfo ? displayName : 'Explore Published Academy Courses'}
            </h1>
            <p className="small mb-3" style={{ color: '#cbd5e1', maxWidth: 640 }}>
              {paramAcademyId
                ? 'Browse published courses, review complete syllabi, and discover upcoming cohorts.'
                : 'Enter an academy custom domain or subdomain to open its live white-label course catalog.'}
            </p>
            <form onSubmit={handleResolveHostname} className="d-flex flex-wrap gap-2" style={{ maxWidth: 520 }}>
              <input
                type="text"
                className="form-control form-control-sm flex-grow-1"
                placeholder="e.g. academy.yourdomain.com"
                value={hostnameInput}
                onChange={(e) => setHostnameInput(e.target.value)}
              />
              <button type="submit" className="btn btn-teal btn-sm px-3" disabled={loading}>
                {loading ? 'Loading...' : 'Find Academy'}
              </button>
            </form>
          </div>
        </div>

        {error && <AlertBanner error={error} onDismiss={() => setError(null)} />}

        {!academyId ? (
          <EmptyState
            icon="bi-compass"
            title="Find an Academy"
            description="Enter an academy's registered domain above to explore its courses, syllabi, and open cohorts."
          />
        ) : loading ? (
          <SkeletonCards count={6} />
        ) : (
          <div className="d-flex flex-column gap-4">
            {/* Courses Grid */}
            <section>
              <div className="d-flex flex-wrap align-items-center justify-content-between gap-2 mb-3">
                <h2 className="h5 fw-bold mb-0">Published Courses ({filteredCourses.length})</h2>
                <input
                  type="search"
                  className="form-control form-control-sm"
                  style={{ maxWidth: 260 }}
                  placeholder="Search courses..."
                  value={search}
                  onChange={(e) => setSearch(e.target.value)}
                />
              </div>

              {filteredCourses.length === 0 ? (
                <EmptyState
                  icon="bi-journal-x"
                  title="No published courses found"
                  description="Check back soon or clear your search filter."
                />
              ) : (
                <div className="row g-3 coh-stagger">
                  {filteredCourses.map((c) => (
                    <div key={c.id} className="col-md-6 col-xl-4">
                      <div className="coh-card h-100 d-flex flex-column p-4">
                        <div className="d-flex align-items-center justify-content-between gap-2 mb-2">
                          <span className="badge text-bg-light border">
                            {COURSE_DIFFICULTY[c.difficultyLevel] || 'All Levels'}
                          </span>
                          <span className="small text-muted text-uppercase">
                            {c.languageCode || 'en'}
                          </span>
                        </div>
                        <h3 className="h6 fw-bold mb-2">{c.title}</h3>
                        <p className="small text-muted flex-grow-1 mb-3">
                          {c.summary || 'Structured curriculum with guided lessons and resources.'}
                        </p>
                        <div className="d-flex flex-wrap gap-2 pt-3 border-top">
                          <Link
                            to={`/academy/${academyId}/courses/${c.slug}`}
                            className="btn btn-teal btn-sm flex-grow-1"
                          >
                            View Course
                          </Link>
                          <button
                            type="button"
                            className="btn btn-light border btn-sm"
                            onClick={() => openCourseSyllabus(c.slug)}
                          >
                            Quick Syllabus
                          </button>
                        </div>
                      </div>
                    </div>
                  ))}
                </div>
              )}
            </section>

            {/* Open Cohorts / Offerings */}
            {offerings.length > 0 && (
              <section>
                <h2 className="h5 fw-bold mb-3">Upcoming Cohorts &amp; Offerings ({offerings.length})</h2>
                <div className="coh-card overflow-hidden">
                  <div className="table-responsive">
                    <table className="table coh-table mb-0">
                      <thead>
                        <tr>
                          <th>Offering</th>
                          <th>Delivery Mode</th>
                          <th>Schedule (UTC)</th>
                          <th className="text-end">Enroll</th>
                        </tr>
                      </thead>
                      <tbody>
                        {offerings.map((item) => {
                          const o = item.offering || item;
                          return (
                            <tr key={o.id}>
                              <td>
                                <div className="fw-semibold">{o.title || o.name}</div>
                                {o.description && (
                                  <div className="small text-muted text-truncate" style={{ maxWidth: 380 }}>
                                    {o.description}
                                  </div>
                                )}
                              </td>
                              <td>
                                <span className="badge text-bg-light border">
                                  {OFFERING_DELIVERY_MODE[o.deliveryMode] || 'Online'}
                                </span>
                              </td>
                              <td className="small text-muted tabular-nums">
                                {o.enrollmentOpensAtUtc ? formatUtc(o.enrollmentOpensAtUtc) : 'Open Enrollment'}
                              </td>
                              <td className="text-end">
                                <Link
                                  to={`/academy/${academyId}/login`}
                                  className="btn btn-outline-primary btn-sm"
                                >
                                  Sign In to Enroll
                                </Link>
                              </td>
                            </tr>
                          );
                        })}
                      </tbody>
                    </table>
                  </div>
                </div>
              </section>
            )}
          </div>
        )}
      </main>

      <DetailDrawer
        open={Boolean(syllabusDetail)}
        title={syllabusDetail?.course?.title || 'Course Syllabus'}
        subtitle={syllabusDetail?.course?.summary || ''}
        onClose={() => setSyllabusDetail(null)}
      >
        {syllabusDetail && (
          <div className="d-flex flex-column gap-3">
            {(syllabusDetail.sections || []).length === 0 ? (
              <div className="small text-muted">No syllabus sections published yet.</div>
            ) : (
              syllabusDetail.sections.map((s, idx) => (
                <div key={s.id || idx} className="border rounded p-3">
                  <div className="fw-semibold small mb-2">
                    {idx + 1}. {s.title}
                  </div>
                  <ul className="list-unstyled mb-0 small d-flex flex-column gap-1">
                    {(s.lessons || []).map((l, li) => (
                      <li key={l.id || li} className="d-flex align-items-center justify-content-between gap-2 text-muted">
                        <span>
                          <i className={`bi ${l.isPreviewable ? 'bi-play-circle text-success' : 'bi-file-text'} me-2`} />
                          {l.title}
                        </span>
                        <span className="tabular-nums">{l.estimatedDurationMinutes || 0} min</span>
                      </li>
                    ))}
                  </ul>
                </div>
              ))
            )}
            <div className="d-flex gap-2 pt-2">
              <Link
                to={`/academy/${academyId}/courses/${syllabusDetail.course?.slug}`}
                className="btn btn-teal btn-sm flex-grow-1"
              >
                Open Full Course Page
              </Link>
              <Link to={`/academy/${academyId}/register`} className="btn btn-light border btn-sm">
                Join as Student
              </Link>
            </div>
          </div>
        )}
      </DetailDrawer>
    </div>
  );
}
