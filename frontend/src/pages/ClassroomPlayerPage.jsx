import React, { useEffect, useMemo, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { useDispatch, useSelector } from 'react-redux';
import { lmsApi } from '../api/lmsApi';
import { fetchMyEnrollmentsThunk } from '../features/lms/lmsSlice';
import { extractApiError } from '../api/axiosClient';
import { pushToast } from '../features/ui/uiSlice';
import { CONTENT_BLOCK_TYPE, LESSON_PROGRESS_STATUS } from '../constants/iamConstants';
import AlertBanner from '../components/common/AlertBanner';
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

function isDirectVideoFile(url) {
  return /\.(mp4|webm|ogg)(\?.*)?$/i.test(url || '');
}

export default function ClassroomPlayerPage() {
  const { enrollmentId } = useParams();
  const dispatch = useDispatch();
  const { academyId } = useSelector((s) => s.auth);

  const [progressData, setProgressData] = useState(null);
  const [courseDetail, setCourseDetail] = useState(null);
  const [sessions, setSessions] = useState([]);
  const [selectedLessonId, setSelectedLessonId] = useState(null);
  const [activeTab, setActiveTab] = useState('lesson'); // lesson | resources | sessions
  const [loading, setLoading] = useState(true);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState(null);

  useEffect(() => {
    if (!academyId || !enrollmentId) return;
    let active = true;
    setLoading(true);
    setError(null);

    (async () => {
      try {
        const progRes = await lmsApi.getEnrollmentProgress(academyId, enrollmentId);
        if (!active) return;
        setProgressData(progRes.data);

        const enr = progRes.data.enrollment;
        const [coursesRes, sessionsRes] = await Promise.allSettled([
          lmsApi.listPublicCourses(academyId),
          lmsApi.listCohortSessions(academyId, enr.cohortId),
        ]);

        if (active && sessionsRes.status === 'fulfilled') {
          setSessions(Array.isArray(sessionsRes.value.data) ? sessionsRes.value.data : []);
        }

        const matchedCourse =
          coursesRes.status === 'fulfilled'
            ? (coursesRes.value.data || []).find((c) => c.id === enr.courseId)
            : null;

        if (matchedCourse?.slug) {
          const detailRes = await lmsApi.getPublicCourseDetail(academyId, matchedCourse.slug);
          if (!active) return;
          setCourseDetail(detailRes.data);
          const firstLesson = detailRes.data.sections?.[0]?.lessons?.[0];
          if (firstLesson) setSelectedLessonId(firstLesson.id);
        }
      } catch (err) {
        if (active) setError(extractApiError(err));
      } finally {
        if (active) setLoading(false);
      }
    })();

    return () => {
      active = false;
    };
  }, [academyId, enrollmentId]);

  const flatLessons = useMemo(() => {
    const list = [];
    for (const sec of courseDetail?.sections || []) {
      for (const les of sec.lessons || []) {
        list.push({ ...les, sectionTitle: sec.title });
      }
    }
    return list;
  }, [courseDetail]);

  const allResources = useMemo(() => {
    const list = [];
    for (const les of flatLessons) {
      for (const blk of les.blocks || []) {
        if (blk.blockType !== 0 && blk.mediaUrl) {
          list.push({ ...blk, lessonTitle: les.title, sectionTitle: les.sectionTitle });
        }
      }
    }
    return list;
  }, [flatLessons]);

  const lessonStatusMap = useMemo(() => {
    const map = new Map();
    for (const lp of progressData?.lessons || []) {
      map.set(lp.lessonId, lp.status);
    }
    return map;
  }, [progressData]);

  const currentIndex = flatLessons.findIndex((l) => l.id === selectedLessonId);
  const selectedLesson = currentIndex >= 0 ? flatLessons[currentIndex] : null;
  const activeStatus = selectedLesson ? lessonStatusMap.get(selectedLesson.id) ?? 0 : 0;

  const handleUpdateStatus = async (lessonId, status, advance = false) => {
    setBusy(true);
    setError(null);
    try {
      const res = await lmsApi.updateLessonProgress(academyId, enrollmentId, lessonId, {
        status,
        lastPositionSeconds: null,
      });
      const updated = await lmsApi.getEnrollmentProgress(academyId, enrollmentId);
      setProgressData(updated.data);
      dispatch(fetchMyEnrollmentsThunk());

      if (status === 2) {
        dispatch(
          pushToast({
            variant: 'success',
            title: 'Lesson completed!',
            message: `Progress updated to ${Math.round(res.data.progressPercentage)}%.`,
          })
        );
        if (advance && currentIndex >= 0 && currentIndex < flatLessons.length - 1) {
          setSelectedLessonId(flatLessons[currentIndex + 1].id);
        }
      }
    } catch (err) {
      setError(extractApiError(err));
    } finally {
      setBusy(false);
    }
  };

  if (loading) return <PageLoadingFallback />;
  if (!progressData) {
    return (
      <div>
        <AlertBanner error={error} />
        <Link to="/learning" className="btn btn-light border btn-sm">Back to Classroom</Link>
      </div>
    );
  }

  const pct = Math.round(progressData.enrollment.progressPercentage || 0);

  return (
    <div className="coh-page-enter">
      {/* Header Progress Band */}
      <div className="coh-card p-3 px-4 mb-3">
        <div className="d-flex flex-wrap align-items-center justify-content-between gap-2 mb-2">
          <div className="d-flex align-items-center gap-3 min-w-0">
            <Link to="/learning" className="btn btn-light border btn-sm flex-shrink-0">
              <i className="bi bi-arrow-left me-1" /> My Courses
            </Link>
            <h5 className="fw-bold mb-0 text-truncate">{courseDetail?.course?.title || 'Course Classroom'}</h5>
          </div>
          <span className="coh-status-pill coh-status-active tabular-nums">
            {progressData.completedLessons} / {progressData.totalLessons} lessons · {pct}%
          </span>
        </div>
        <div className="coh-progress" style={{ height: 10 }}>
          <div className="coh-progress-bar teal" style={{ width: `${pct}%` }} />
        </div>
      </div>

      {pct >= 100 && (
        <div className="alert alert-success d-flex align-items-center gap-2 py-2 small mb-3 coh-arise">
          <i className="bi bi-trophy-fill fs-5" />
          <span><strong>Congratulations!</strong> You have completed every lesson in this course.</span>
        </div>
      )}

      {error && <AlertBanner error={error} onDismiss={() => setError(null)} />}

      <div className="row g-3">
        {/* Left: Curriculum Sidebar */}
        <div className="col-lg-4">
          <div className="coh-card overflow-hidden">
            <div className="coh-card-header bg-light">
              <span className="small fw-bold text-uppercase text-muted">Course Curriculum</span>
            </div>
            <div style={{ maxHeight: 620, overflowY: 'auto' }}>
              {(courseDetail?.sections || []).map((sec) => (
                <div key={sec.id}>
                  <div className="px-3 py-2 bg-light border-bottom small fw-bold text-dark">
                    {sec.title}
                  </div>
                  {(sec.lessons || []).map((les) => {
                    const st = lessonStatusMap.get(les.id) ?? 0;
                    const isSel = selectedLessonId === les.id && activeTab === 'lesson';
                    return (
                      <div
                        key={les.id}
                        className={`coh-role-item d-flex align-items-center justify-content-between gap-2 ${isSel ? 'selected' : ''}`}
                        onClick={() => {
                          setSelectedLessonId(les.id);
                          setActiveTab('lesson');
                        }}
                      >
                        <div className="min-w-0">
                          <div className="small fw-medium text-truncate">{les.title}</div>
                          {les.estimatedDurationMinutes && (
                            <div className="text-muted" style={{ fontSize: '0.72rem' }}>
                              {les.estimatedDurationMinutes} min
                            </div>
                          )}
                        </div>
                        <i
                          className={`bi ${
                            st === 2
                              ? 'bi-check-circle-fill text-success'
                              : st === 1
                                ? 'bi-play-circle-fill text-primary'
                                : 'bi-circle text-muted'
                          }`}
                        />
                      </div>
                    );
                  })}
                </div>
              ))}
            </div>
          </div>
        </div>

        {/* Right: Main Classroom Stage */}
        <div className="col-lg-8">
          <div className="coh-card overflow-hidden h-100">
            <div className="coh-card-header bg-light flex-wrap">
              <div className="coh-segmented">
                <button type="button" className={activeTab === 'lesson' ? 'active' : ''} onClick={() => setActiveTab('lesson')}>
                  <i className="bi bi-play-btn me-1" /> Lesson
                </button>
                <button type="button" className={activeTab === 'resources' ? 'active' : ''} onClick={() => setActiveTab('resources')}>
                  <i className="bi bi-folder2-open me-1" /> Resources ({allResources.length})
                </button>
                <button type="button" className={activeTab === 'sessions' ? 'active' : ''} onClick={() => setActiveTab('sessions')}>
                  <i className="bi bi-calendar-event me-1" /> Sessions ({sessions.length})
                </button>
              </div>
            </div>

            <div className="p-4">
              {activeTab === 'lesson' ? (
                !selectedLesson ? (
                  <div className="text-center text-muted small py-5">Select a lesson from the curriculum to begin.</div>
                ) : (
                  <div key={selectedLesson.id} className="coh-page-enter">
                    <div className="d-flex flex-wrap align-items-start justify-content-between gap-2 pb-3 mb-3 border-bottom">
                      <div>
                        <div className="small text-muted">{selectedLesson.sectionTitle}</div>
                        <h5 className="fw-bold mb-1">{selectedLesson.title}</h5>
                        {selectedLesson.summary && <p className="small text-secondary mb-0">{selectedLesson.summary}</p>}
                      </div>
                      <span className={`coh-status-pill ${activeStatus === 2 ? 'coh-status-active' : activeStatus === 1 ? 'coh-status-sky' : 'coh-status-inactive'}`}>
                        {LESSON_PROGRESS_STATUS[activeStatus]}
                      </span>
                    </div>

                    <div className="d-flex flex-column gap-3 mb-4">
                      {(selectedLesson.blocks || []).length === 0 ? (
                        <div className="small text-muted">No lesson content blocks attached yet.</div>
                      ) : (
                        selectedLesson.blocks.map((blk) => {
                          const embed = blk.blockType === 1 ? getVideoEmbedUrl(blk.mediaUrl) : null;
                          const directVid = blk.blockType === 1 && isDirectVideoFile(blk.mediaUrl);

                          return (
                            <div key={blk.id} className="p-3 rounded-3 border bg-light">
                              <div className="small fw-bold text-uppercase text-muted mb-1" style={{ fontSize: '0.7rem' }}>
                                {CONTENT_BLOCK_TYPE[blk.blockType] || 'Content'}
                              </div>
                              {blk.title && <h6 className="fw-semibold mb-2">{blk.title}</h6>}
                              {blk.textContent && (
                                <p className="small mb-2" style={{ lineHeight: 1.75, whiteSpace: 'pre-wrap' }}>
                                  {blk.textContent}
                                </p>
                              )}
                              {embed ? (
                                <div className="ratio ratio-16x9 rounded-3 overflow-hidden border bg-dark">
                                  <iframe src={embed} title={blk.title || 'Lesson video'} allowFullScreen />
                                </div>
                              ) : directVid ? (
                                <video controls className="w-100 rounded-3 border bg-dark" src={blk.mediaUrl} />
                              ) : blk.mediaUrl ? (
                                <a href={blk.mediaUrl} target="_blank" rel="noreferrer" className="btn btn-outline-primary btn-sm mt-1">
                                  <i className="bi bi-box-arrow-up-right me-1" /> Open {CONTENT_BLOCK_TYPE[blk.blockType]}
                                </a>
                              ) : null}
                            </div>
                          );
                        })
                      )}
                    </div>

                    <div className="d-flex flex-wrap justify-content-between align-items-center gap-2 pt-3 border-top">
                      <button
                        type="button"
                        className="btn btn-light border btn-sm"
                        disabled={currentIndex <= 0}
                        onClick={() => setSelectedLessonId(flatLessons[currentIndex - 1].id)}
                      >
                        <i className="bi bi-chevron-left me-1" /> Previous
                      </button>

                      <div className="d-flex flex-wrap gap-2">
                        {activeStatus === 0 && (
                          <button
                            type="button"
                            className="btn btn-outline-primary btn-sm"
                            disabled={busy}
                            onClick={() => handleUpdateStatus(selectedLesson.id, 1)}
                          >
                            Mark In Progress
                          </button>
                        )}
                        {activeStatus !== 2 && (
                          <button
                            type="button"
                            className="btn btn-teal btn-sm px-3"
                            disabled={busy}
                            onClick={() => handleUpdateStatus(selectedLesson.id, 2, true)}
                          >
                            <i className="bi bi-check2-circle me-1" />
                            {currentIndex < flatLessons.length - 1 ? 'Complete & Next Lesson' : 'Complete Course'}
                          </button>
                        )}
                        {activeStatus === 2 && currentIndex < flatLessons.length - 1 && (
                          <button
                            type="button"
                            className="btn btn-primary btn-sm"
                            onClick={() => setSelectedLessonId(flatLessons[currentIndex + 1].id)}
                          >
                            Next Lesson <i className="bi bi-chevron-right ms-1" />
                          </button>
                        )}
                      </div>
                    </div>
                  </div>
                )
              ) : activeTab === 'resources' ? (
                allResources.length === 0 ? (
                  <div className="text-center text-muted small py-5">No downloadable or external resources in this course.</div>
                ) : (
                  <div className="d-flex flex-column gap-2">
                    {allResources.map((r) => (
                      <div key={r.id} className="p-3 rounded-3 border bg-light d-flex align-items-center justify-content-between gap-2">
                        <div className="min-w-0">
                          <div className="fw-semibold small text-truncate">{r.title || CONTENT_BLOCK_TYPE[r.blockType]}</div>
                          <div className="small text-muted">{r.lessonTitle} · {CONTENT_BLOCK_TYPE[r.blockType]}</div>
                        </div>
                        <a href={r.mediaUrl} target="_blank" rel="noreferrer" className="btn btn-outline-primary btn-sm flex-shrink-0">
                          <i className="bi bi-box-arrow-up-right me-1" /> Open
                        </a>
                      </div>
                    ))}
                  </div>
                )
              ) : sessions.length === 0 ? (
                <div className="text-center text-muted small py-5">No live sessions scheduled for this cohort yet.</div>
              ) : (
                <div className="d-flex flex-column gap-2">
                  {sessions.map((s) => (
                    <div key={s.id} className="p-3 rounded-3 border bg-light d-flex flex-wrap align-items-center justify-content-between gap-2">
                      <div>
                        <div className="fw-semibold small">{s.title}</div>
                        <div className="small text-muted tabular-nums">
                          {formatUtc(s.startsAtUtc)} — {formatUtc(s.endsAtUtc)}
                          {s.locationLabel && <span className="ms-2">· {s.locationLabel}</span>}
                        </div>
                      </div>
                      {s.meetingUrl && (
                        <a href={s.meetingUrl} target="_blank" rel="noreferrer" className="btn btn-teal btn-sm">
                          <i className="bi bi-camera-video me-1" /> Join Meeting
                        </a>
                      )}
                    </div>
                  ))}
                </div>
              )}
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}
