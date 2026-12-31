import React, { useEffect, useMemo, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { lmsApi } from '../api/lmsApi';
import { extractApiError } from '../api/axiosClient';
import {
  CONTENT_BLOCK_TYPE,
  COURSE_DIFFICULTY,
  OFFERING_DELIVERY_MODE,
} from '../constants/iamConstants';
import AlertBanner from '../components/common/AlertBanner';
import AppModal from '../components/common/AppModal';
import { PageLoadingFallback } from '../components/common/SkeletonLoader';
import { formatUtc } from '../utils/formatters';

function getVideoEmbedUrl(url) {
  if (!url) return null;
  try {
    const u = new URL(url);
    if (u.hostname.includes('youtube.com') && u.searchParams.get('v')) {
      return `https://www.youtube.com/embed/${u.searchParams.get('v')}`;
    }
    if (u.hostname.includes('youtu.be')) {
      return `https://www.youtube.com/embed/${u.pathname.replace('/', '')}`;
    }
    if (u.hostname.includes('vimeo.com')) {
      const id = u.pathname.split('/').filter(Boolean).pop();
      if (id && /^\d+$/.test(id)) return `https://player.vimeo.com/video/${id}`;
    }
  } catch {
    return null;
  }
  return null;
}

export default function PublicCourseDetailPage() {
  const { academyId, slug } = useParams();
  const [detail, setDetail] = useState(null);
  const [academyInfo, setAcademyInfo] = useState(null);
  const [offerings, setOfferings] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState(null);
  const [previewLesson, setPreviewLesson] = useState(null);

  useEffect(() => {
    if (!academyId || !slug) return;
    setLoading(true);
    setError(null);
    Promise.all([
      lmsApi.getPublicAcademyProfile(academyId).catch(() => ({ data: null })),
      lmsApi.getPublicCourseDetail(academyId, slug),
      lmsApi.listPublicOfferings(academyId).catch(() => ({ data: [] })),
    ])
      .then(([pRes, dRes, oRes]) => {
        if (pRes.data) setAcademyInfo(pRes.data);
        setDetail(dRes.data);
        setOfferings(Array.isArray(oRes.data) ? oRes.data : []);
      })
      .catch((err) => setError(extractApiError(err)))
      .finally(() => setLoading(false));
  }, [academyId, slug]);

  const matchingOfferings = useMemo(() => {
    if (!detail?.course?.id) return [];
    return offerings.filter((o) => (o.offering?.courseId || o.courseId) === detail.course.id);
  }, [offerings, detail]);

  const totalLessons = useMemo(
    () => (detail?.sections || []).reduce((sum, s) => sum + (s.lessons?.length || 0), 0),
    [detail]
  );

  const totalMinutes = useMemo(
    () =>
      (detail?.sections || []).reduce(
        (sum, s) =>
          sum + (s.lessons || []).reduce((ls, l) => ls + (l.estimatedDurationMinutes || 0), 0),
        0
      ),
    [detail]
  );

  return (
    <div className="min-vh-100 d-flex flex-column" style={{ background: 'var(--coh-canvas)' }}>
      <header className="coh-topbar">
        <div className="d-flex align-items-center gap-3 min-w-0">
          <Link to={`/academy/${academyId}/catalog`} className="btn btn-light border btn-sm flex-shrink-0">
            <i className="bi bi-arrow-left me-1" /> {academyInfo?.displayName || 'Catalog'}
          </Link>
          <span className="fw-bold text-truncate small">{detail?.course?.title || 'Course Detail'}</span>
        </div>
        <div className="d-flex align-items-center gap-2 flex-shrink-0">
          <Link to={`/academy/${academyId}/login`} className="btn btn-light border btn-sm px-3">
            Sign In
          </Link>
          <Link to={`/academy/${academyId}/register`} className="btn btn-teal btn-sm px-3">
            Register
          </Link>
        </div>
      </header>

      <main className="coh-content flex-grow-1 w-100 mx-auto coh-page-enter" style={{ maxWidth: 1320 }}>
        {error && <AlertBanner error={error} />}
        {loading ? (
          <PageLoadingFallback />
        ) : !detail ? (
          <div className="coh-card p-5 text-center text-muted small">Course not found or not published.</div>
        ) : (
          <div className="row g-4">
            <div className="col-lg-8">
              <div
                className="coh-hero-band mb-4"
                style={{ background: 'linear-gradient(135deg, #0f172a 0%, #134e4a 60%, #0f766e 100%)' }}
              >
                <div className="position-relative" style={{ zIndex: 1 }}>
                  <div className="d-flex flex-wrap gap-2 mb-2">
                    <span className="badge" style={{ background: 'rgba(255,255,255,0.18)', color: '#fff' }}>
                      {COURSE_DIFFICULTY[detail.course.difficultyLevel] || 'All Levels'}
                    </span>
                    <span className="badge" style={{ background: 'rgba(255,255,255,0.18)', color: '#fff' }}>
                      {(detail.course.languageCode || 'en').toUpperCase()}
                    </span>
                  </div>
                  <h1 className="h2 fw-bold text-white coh-display mb-2">{detail.course.title}</h1>
                  {detail.course.summary && (
                    <p className="small mb-3" style={{ color: '#e2e8f0', maxWidth: 680 }}>
                      {detail.course.summary}
                    </p>
                  )}
                  <div className="d-flex flex-wrap gap-3 small" style={{ color: '#cbd5e1' }}>
                    <span><i className="bi bi-collection me-1" />{detail.sections?.length || 0} sections</span>
                    <span><i className="bi bi-play-circle me-1" />{totalLessons} lessons</span>
                    <span><i className="bi bi-clock me-1" />{totalMinutes} min</span>
                  </div>
                </div>
              </div>

              {detail.description && (
                <div className="coh-card p-4 mb-4">
                  <h2 className="h6 fw-bold mb-2">About This Course</h2>
                  <p className="small text-secondary mb-0" style={{ whiteSpace: 'pre-line' }}>
                    {detail.description}
                  </p>
                </div>
              )}

              {(detail.learningOutcomes || []).length > 0 && (
                <div className="coh-card p-4 mb-4">
                  <h2 className="h6 fw-bold mb-3">What You Will Learn</h2>
                  <div className="row g-2">
                    {detail.learningOutcomes.map((outcome, i) => (
                      <div key={i} className="col-md-6 small d-flex align-items-start gap-2">
                        <i className="bi bi-check2-circle text-success mt-1" />
                        <span>{outcome}</span>
                      </div>
                    ))}
                  </div>
                </div>
              )}

              <div className="coh-card p-4">
                <h2 className="h6 fw-bold mb-3">Course Syllabus</h2>
                {(detail.sections || []).length === 0 ? (
                  <p className="small text-muted mb-0">Syllabus sections are being prepared.</p>
                ) : (
                  <div className="d-flex flex-column gap-3">
                    {detail.sections.map((section, si) => (
                      <div key={section.id || si} className="border rounded-3 overflow-hidden">
                        <div className="px-3 py-2 bg-light border-bottom d-flex justify-content-between align-items-center">
                          <span className="fw-semibold small">
                            Section {si + 1}: {section.title}
                          </span>
                          <span className="small text-muted">{section.lessons?.length || 0} lessons</span>
                        </div>
                        <div className="divide-y">
                          {(section.lessons || []).map((lesson, li) => (
                            <div
                              key={lesson.id || li}
                              className="px-3 py-2 d-flex align-items-center justify-content-between gap-2 border-top small"
                            >
                              <div className="d-flex align-items-center gap-2 min-w-0">
                                <i className={`bi ${lesson.isPreviewable ? 'bi-play-circle-fill text-success' : 'bi-lock text-muted'}`} />
                                <span className="text-truncate">{lesson.title}</span>
                              </div>
                              <div className="d-flex align-items-center gap-2 flex-shrink-0">
                                <span className="text-muted tabular-nums">{lesson.estimatedDurationMinutes || 0} min</span>
                                {lesson.isPreviewable && (
                                  <button
                                    type="button"
                                    className="btn btn-outline-primary btn-sm py-0 px-2"
                                    onClick={() => setPreviewLesson(lesson)}
                                  >
                                    Preview
                                  </button>
                                )}
                              </div>
                            </div>
                          ))}
                        </div>
                      </div>
                    ))}
                  </div>
                )}
              </div>
            </div>

            <div className="col-lg-4">
              <div className="coh-card p-4 position-sticky" style={{ top: 76 }}>
                <h2 className="h6 fw-bold mb-2">Ready to start learning?</h2>
                <p className="small text-muted mb-3">
                  Create your student account or sign in to enroll in an open cohort.
                </p>
                <div className="d-grid gap-2 mb-4">
                  <Link to={`/academy/${academyId}/register`} className="btn btn-teal btn-sm py-2">
                    Join as Student
                  </Link>
                  <Link to={`/academy/${academyId}/login`} className="btn btn-light border btn-sm py-2">
                    Sign In
                  </Link>
                </div>

                <h3 className="small fw-bold text-uppercase text-muted mb-2">Open Offerings &amp; Cohorts</h3>
                {matchingOfferings.length === 0 ? (
                  <p className="small text-muted mb-0">No public cohorts are currently open.</p>
                ) : (
                  <div className="d-flex flex-column gap-2">
                    {matchingOfferings.map((item) => {
                      const o = item.offering || item;
                      return (
                        <div key={o.id} className="border rounded p-3 small">
                          <div className="fw-semibold mb-1">{o.title || o.name}</div>
                          <div className="text-muted">
                            {OFFERING_DELIVERY_MODE[o.deliveryMode] || 'Online'}
                            {o.enrollmentOpensAtUtc ? ` · ${formatUtc(o.enrollmentOpensAtUtc)}` : ''}
                          </div>
                        </div>
                      );
                    })}
                  </div>
                )}
              </div>
            </div>
          </div>
        )}
      </main>

      <AppModal
        open={Boolean(previewLesson)}
        title={previewLesson?.title || 'Lesson Preview'}
        subtitle={previewLesson?.summary || 'Free preview lesson'}
        onClose={() => setPreviewLesson(null)}
        size="lg"
      >
        {previewLesson && (
          <div className="d-flex flex-column gap-3">
            {(previewLesson.blocks || []).length === 0 ? (
              <p className="small text-muted mb-0">No preview content blocks attached to this lesson.</p>
            ) : (
              previewLesson.blocks.map((block, bi) => {
                const embed = getVideoEmbedUrl(block.mediaUrl);
                return (
                  <div key={block.id || bi} className="border rounded p-3">
                    <div className="d-flex align-items-center justify-content-between mb-2">
                      <span className="fw-semibold small">{block.title || CONTENT_BLOCK_TYPE[block.blockType] || 'Content'}</span>
                      <span className="badge text-bg-light border small">
                        {CONTENT_BLOCK_TYPE[block.blockType] || 'Block'}
                      </span>
                    </div>
                    {embed ? (
                      <div className="ratio ratio-16x9 mb-2">
                        <iframe src={embed} title={block.title || 'Preview Video'} allowFullScreen />
                      </div>
                    ) : block.mediaUrl ? (
                      <a href={block.mediaUrl} target="_blank" rel="noreferrer" className="btn btn-outline-primary btn-sm mb-2">
                        Open Resource <i className="bi bi-box-arrow-up-right ms-1" />
                      </a>
                    ) : null}
                    {block.textContent && (
                      <p className="small text-secondary mb-0" style={{ whiteSpace: 'pre-line' }}>
                        {block.textContent}
                      </p>
                    )}
                  </div>
                );
              })
            )}
          </div>
        )}
      </AppModal>
    </div>
  );
}
