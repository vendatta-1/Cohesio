import React, { useEffect, useMemo, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { useDispatch, useSelector } from 'react-redux';
import { fetchMyEnrollmentsThunk, fetchMyProfileThunk } from '../features/lms/lmsSlice';
import { pushToast } from '../features/ui/uiSlice';
import { lmsApi } from '../api/lmsApi';
import { extractApiError } from '../api/axiosClient';
import {
  CONTENT_BLOCK_TYPE,
  ENROLLMENT_STATUS,
  LESSON_PROGRESS_STATUS,
  OFFERING_DELIVERY_MODE,
} from '../constants/iamConstants';
import AlertBanner from '../components/common/AlertBanner';
import ConfirmModal from '../components/common/ConfirmModal';
import EmptyState from '../components/common/EmptyState';
import { SkeletonCards } from '../components/common/SkeletonLoader';
import { formatUtc } from '../utils/formatters';

export default function LearningPage() {
  const navigate = useNavigate();
  const dispatch = useDispatch();
  const { academyId } = useSelector((s) => s.auth);
  const { myEnrollments, publicOfferings, publicCourses, myProfile, loading, error } = useSelector((s) => s.lms);

  const [tab, setTab] = useState('my'); // my | browse
  const [busy, setBusy] = useState(false);
  const [localError, setLocalError] = useState(null);
  const [withdrawTarget, setWithdrawTarget] = useState(null);

  // Interactive Classroom Player state
  const [activeEnrollmentId, setActiveEnrollmentId] = useState(null);
  const [progressData, setProgressData] = useState(null);
  const [courseDetail, setCourseDetail] = useState(null);
  const [selectedLesson, setSelectedLesson] = useState(null);

  useEffect(() => {
    if (!academyId) return;
    dispatch(fetchMyEnrollmentsThunk());
    dispatch(fetchMyProfileThunk());
  }, [academyId, dispatch]);

  const courseById = useMemo(() => new Map(publicCourses.map((c) => [c.id, c])), [publicCourses]);
  const offeringById = useMemo(
    () => new Map(publicOfferings.map((po) => [po.offering.id, po.offering])),
    [publicOfferings]
  );

  const openClassroom = async (enrollment) => {
    setActiveEnrollmentId(enrollment.id);
    setLocalError(null);
    setSelectedLesson(null);
    try {
      const progRes = await lmsApi.getEnrollmentProgress(academyId, enrollment.id);
      setProgressData(progRes.data);

      const course = courseById.get(enrollment.courseId);
      if (course?.slug) {
        const detailRes = await lmsApi.getPublicCourseDetail(academyId, course.slug);
        setCourseDetail(detailRes.data);
        const firstLesson = detailRes.data.sections?.[0]?.lessons?.[0] || null;
        setSelectedLesson(firstLesson);
      } else {
        setCourseDetail(null);
      }
    } catch (err) {
      setLocalError(extractApiError(err));
    }
  };

  const handleUpdateLesson = async (lessonId, status) => {
    if (!activeEnrollmentId) return;
    setBusy(true);
    setLocalError(null);
    try {
      const res = await lmsApi.updateLessonProgress(academyId, activeEnrollmentId, lessonId, {
        status,
        lastPositionSeconds: null,
      });
      const updated = await lmsApi.getEnrollmentProgress(academyId, activeEnrollmentId);
      setProgressData(updated.data);
      dispatch(fetchMyEnrollmentsThunk());
      if (status === 2) {
        dispatch(
          pushToast({
            variant: 'success',
            title: 'Lesson completed!',
            message: `Course progress is now ${Math.round(res.data.progressPercentage)}%.`,
          })
        );
      }
    } catch (err) {
      setLocalError(extractApiError(err));
    } finally {
      setBusy(false);
    }
  };

  const handleEnroll = async (cohortId) => {
    setBusy(true);
    setLocalError(null);
    try {
      await lmsApi.enrollInCohort(academyId, {
        cohortId,
        personId: myProfile?.person?.id || null,
      });
      dispatch(pushToast({ variant: 'success', title: 'Enrolled successfully!', message: 'You can now start learning in My Classroom.' }));
      await dispatch(fetchMyEnrollmentsThunk());
      setTab('my');
    } catch (err) {
      setLocalError(extractApiError(err));
    } finally {
      setBusy(false);
    }
  };

  const handleWithdraw = async () => {
    if (!withdrawTarget) return;
    const id = withdrawTarget.id;
    setWithdrawTarget(null);
    setBusy(true);
    try {
      await lmsApi.withdrawEnrollment(academyId, id);
      dispatch(pushToast({ variant: 'warning', title: 'Enrollment withdrawn', message: 'You have withdrawn from this cohort.' }));
      if (activeEnrollmentId === id) {
        setActiveEnrollmentId(null);
        setProgressData(null);
      }
      dispatch(fetchMyEnrollmentsThunk());
    } catch (err) {
      setLocalError(extractApiError(err));
    } finally {
      setBusy(false);
    }
  };

  const lessonStatusMap = useMemo(() => {
    const map = new Map();
    for (const lp of progressData?.lessons || []) {
      map.set(lp.lessonId, lp.status);
    }
    return map;
  }, [progressData]);

  // Interactive Classroom View
  if (activeEnrollmentId && progressData) {
    const pct = Math.round(progressData.enrollment.progressPercentage || 0);
    const activeLessonStatus = selectedLesson ? lessonStatusMap.get(selectedLesson.id) ?? 0 : 0;

    return (
      <div className="coh-page-enter">
        <div className="d-flex flex-wrap align-items-center justify-content-between gap-2 mb-3">
          <button
            type="button"
            className="btn btn-light border btn-sm"
            onClick={() => {
              setActiveEnrollmentId(null);
              setProgressData(null);
              setCourseDetail(null);
            }}
          >
            <i className="bi bi-arrow-left me-1" /> Back to My Enrollments
          </button>
          <span className="coh-status-pill coh-status-active tabular-nums">
            {progressData.completedLessons} / {progressData.totalLessons} lessons · {pct}% complete
          </span>
        </div>

        <div className="coh-card p-3 px-4 mb-3">
          <div className="d-flex align-items-center justify-content-between mb-2">
            <h5 className="fw-bold mb-0">{courseDetail?.course?.title || 'Course Classroom'}</h5>
            <span className="small fw-bold text-success tabular-nums">{pct}%</span>
          </div>
          <div className="coh-progress" style={{ height: 10 }}>
            <div className="coh-progress-bar teal" style={{ width: `${pct}%` }} />
          </div>
        </div>

        {localError && <AlertBanner error={localError} onDismiss={() => setLocalError(null)} />}

        <div className="row g-3">
          {/* Syllabus Sidebar */}
          <div className="col-lg-4">
            <div className="coh-card overflow-hidden">
              <div className="coh-card-header bg-light">
                <span className="small fw-bold text-uppercase text-muted">Syllabus</span>
              </div>
              <div style={{ maxHeight: 560, overflowY: 'auto' }}>
                {(courseDetail?.sections || []).map((sec) => (
                  <div key={sec.id}>
                    <div className="px-3 py-2 bg-light border-bottom small fw-bold text-dark">
                      {sec.title}
                    </div>
                    {(sec.lessons || []).map((les) => {
                      const st = lessonStatusMap.get(les.id) ?? 0;
                      const isSel = selectedLesson?.id === les.id;
                      return (
                        <div
                          key={les.id}
                          className={`coh-role-item d-flex align-items-center justify-content-between gap-2 ${isSel ? 'selected' : ''}`}
                          onClick={() => setSelectedLesson(les)}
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

          {/* Lesson Content Area */}
          <div className="col-lg-8">
            <div className="coh-card p-4 h-100">
              {!selectedLesson ? (
                <EmptyState icon="bi-book" tone="teal" title="Select a lesson" description="Choose a lesson from the syllabus to start learning." />
              ) : (
                <div className="coh-page-enter" key={selectedLesson.id}>
                  <div className="d-flex flex-wrap align-items-center justify-content-between gap-2 pb-3 mb-3 border-bottom">
                    <div>
                      <h5 className="fw-bold mb-1">{selectedLesson.title}</h5>
                      {selectedLesson.summary && <p className="small text-muted mb-0">{selectedLesson.summary}</p>}
                    </div>
                    <span className={`coh-status-pill ${activeLessonStatus === 2 ? 'coh-status-active' : activeLessonStatus === 1 ? 'coh-status-sky' : 'coh-status-inactive'}`}>
                      {LESSON_PROGRESS_STATUS[activeLessonStatus]}
                    </span>
                  </div>

                  <div className="d-flex flex-column gap-3 mb-4">
                    {(selectedLesson.blocks || []).length === 0 ? (
                      <div className="small text-muted">No content blocks attached to this lesson yet.</div>
                    ) : (
                      selectedLesson.blocks.map((blk) => (
                        <div key={blk.id} className="p-3 rounded-3 border bg-light">
                          <div className="small fw-bold text-uppercase text-muted mb-1" style={{ fontSize: '0.7rem' }}>
                            {CONTENT_BLOCK_TYPE[blk.blockType] || 'Content'}
                          </div>
                          {blk.title && <div className="fw-semibold mb-1">{blk.title}</div>}
                          {blk.textContent && <p className="mb-0 small" style={{ lineHeight: 1.65 }}>{blk.textContent}</p>}
                          {blk.mediaUrl && (
                            <a href={blk.mediaUrl} target="_blank" rel="noreferrer" className="btn btn-outline-primary btn-sm mt-2">
                              <i className="bi bi-box-arrow-up-right me-1" /> Open Resource
                            </a>
                          )}
                        </div>
                      ))
                    )}
                  </div>

                  <div className="d-flex flex-wrap gap-2 pt-3 border-top">
                    {activeLessonStatus !== 1 && activeLessonStatus !== 2 && (
                      <button
                        type="button"
                        className="btn btn-outline-primary btn-sm"
                        disabled={busy}
                        onClick={() => handleUpdateLesson(selectedLesson.id, 1)}
                      >
                        <i className="bi bi-play-fill me-1" /> Mark In Progress
                      </button>
                    )}
                    {activeLessonStatus !== 2 && (
                      <button
                        type="button"
                        className="btn btn-teal btn-sm px-3"
                        disabled={busy}
                        onClick={() => handleUpdateLesson(selectedLesson.id, 2)}
                      >
                        <i className="bi bi-check2-circle me-1" /> Complete Lesson
                      </button>
                    )}
                  </div>
                </div>
              )}
            </div>
          </div>
        </div>
      </div>
    );
  }

  return (
    <div>
      <div className="d-flex flex-wrap align-items-center justify-content-between gap-3 mb-4">
        <div>
          <h4 className="fw-bold mb-1">Learning &amp; Classroom</h4>
          <p className="text-muted small mb-0">
            Track your active enrollments, complete lessons, and enroll in open academy cohorts.
          </p>
        </div>
        <div className="coh-segmented">
          <button type="button" className={tab === 'my' ? 'active' : ''} onClick={() => setTab('my')}>
            <i className="bi bi-mortarboard me-1" /> My Enrollments ({myEnrollments.length})
          </button>
          <button type="button" className={tab === 'browse' ? 'active' : ''} onClick={() => setTab('browse')}>
            <i className="bi bi-compass me-1" /> Browse Open Cohorts
          </button>
        </div>
      </div>

      {(error || localError) && <AlertBanner error={localError || error} onDismiss={() => setLocalError(null)} />}

      {tab === 'my' ? (
        loading && myEnrollments.length === 0 ? (
          <SkeletonCards count={3} />
        ) : myEnrollments.length === 0 ? (
          <div className="coh-card">
            <EmptyState
              icon="bi-mortarboard"
              tone="teal"
              title="You are not enrolled in any cohorts yet"
              description="Browse open published cohorts to start learning right away."
              actionLabel="Browse Open Cohorts"
              onAction={() => setTab('browse')}
            />
          </div>
        ) : (
          <div className="row g-3 coh-stagger">
            {myEnrollments.map((enr) => {
              const offering = offeringById.get(enr.courseOfferingId);
              const course = courseById.get(enr.courseId);
              const pct = Math.round(enr.progressPercentage || 0);
              return (
                <div key={enr.id} className="col-md-6 col-xl-4">
                  <div className="coh-course-card">
                    <div className="coh-course-banner beginner">
                      <span className="coh-status-pill bg-white text-dark">
                        {ENROLLMENT_STATUS[enr.status]}
                      </span>
                      <span className="fw-bold tabular-nums">{pct}%</span>
                    </div>
                    <div className="p-3 d-flex flex-column flex-grow-1">
                      <h6 className="fw-bold mb-1">{course?.title || offering?.title || 'Enrolled Course'}</h6>
                      <div className="small text-muted mb-3">Enrolled {formatUtc(enr.enrolledAtUtc)}</div>

                      <div className="coh-progress mb-3">
                        <div className="coh-progress-bar teal" style={{ width: `${pct}%` }} />
                      </div>

                      <div className="d-flex gap-2 mt-auto pt-2 border-top">
                        {enr.status !== 2 && (
                          <button
                            type="button"
                            className="btn btn-teal btn-sm flex-grow-1"
                            onClick={() => navigate(`/learning/enrollments/${enr.id}`)}
                          >
                            <i className="bi bi-play-circle me-1" /> {pct > 0 ? 'Continue Learning' : 'Open Classroom'}
                          </button>
                        )}
                        {enr.status === 0 && (
                          <button
                            type="button"
                            className="btn btn-outline-danger btn-sm"
                            onClick={() => setWithdrawTarget(enr)}
                            title="Withdraw"
                          >
                            <i className="bi bi-box-arrow-left" />
                          </button>
                        )}
                      </div>
                    </div>
                  </div>
                </div>
              );
            })}
          </div>
        )
      ) : publicOfferings.length === 0 ? (
        <div className="coh-card">
          <EmptyState
            icon="bi-calendar-x"
            tone="amber"
            title="No published cohorts available"
            description="Check back once academy staff publish offerings and cohorts."
          />
        </div>
      ) : (
        <div className="row g-3 coh-stagger">
          {publicOfferings.map(({ offering, cohorts }) => (
            <div key={offering.id} className="col-md-6">
              <div className="coh-card p-4 h-100">
                <div className="d-flex align-items-start justify-content-between gap-2 mb-2">
                  <div>
                    <h6 className="fw-bold mb-1">{offering.title}</h6>
                    <span className="coh-status-pill coh-status-sky">
                      {OFFERING_DELIVERY_MODE[offering.deliveryMode]}
                    </span>
                  </div>
                  <span className="fw-bold tabular-nums">{offering.currency} {offering.priceAmount}</span>
                </div>

                {cohorts.length === 0 ? (
                  <div className="small text-muted mt-3">No open cohorts scheduled yet.</div>
                ) : (
                  <div className="d-flex flex-column gap-2 mt-3">
                    {cohorts.map((c) => {
                      const enrolled = myEnrollments.some((e) => e.cohortId === c.id && e.status !== 2);
                      return (
                        <div key={c.id} className="p-2 px-3 rounded border bg-light d-flex align-items-center justify-content-between gap-2">
                          <div>
                            <div className="small fw-semibold">{c.name}</div>
                            <div className="text-muted" style={{ fontSize: '0.73rem' }}>
                              Starts {formatUtc(c.startsAtUtc)}
                            </div>
                          </div>
                          <button
                            type="button"
                            className={`btn btn-sm ${enrolled ? 'btn-outline-success' : 'btn-teal'}`}
                            disabled={busy || enrolled}
                            onClick={() => handleEnroll(c.id)}
                          >
                            {enrolled ? 'Enrolled' : 'Enroll'}
                          </button>
                        </div>
                      );
                    })}
                  </div>
                )}
              </div>
            </div>
          ))}
        </div>
      )}

      <ConfirmModal
        open={Boolean(withdrawTarget)}
        title="Withdraw from cohort?"
        message="Your enrollment status will change to Withdrawn."
        confirmLabel="Withdraw"
        confirmVariant="danger"
        onCancel={() => setWithdrawTarget(null)}
        onConfirm={handleWithdraw}
      />
    </div>
  );
}
