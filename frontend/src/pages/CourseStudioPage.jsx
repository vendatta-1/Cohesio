import React, { useCallback, useEffect, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { useDispatch, useSelector } from 'react-redux';
import { lmsApi } from '../api/lmsApi';
import { extractApiError } from '../api/axiosClient';
import { pushToast } from '../features/ui/uiSlice';
import {
  CONTENT_BLOCK_TYPE,
  COURSE_STATUS,
  COURSE_VERSION_STATUS,
} from '../constants/iamConstants';
import AlertBanner from '../components/common/AlertBanner';
import ConfirmModal from '../components/common/ConfirmModal';
import CopyIdChip from '../components/common/CopyIdChip';
import { PageLoadingFallback } from '../components/common/SkeletonLoader';

function hydrateSections(apiSections) {
  return (apiSections || []).map((s) => ({
    title: s.title || '',
    summary: s.summary || '',
    lessons: (s.lessons || []).map((l) => ({
      title: l.title || '',
      summary: l.summary || '',
      estimatedDurationMinutes: l.estimatedDurationMinutes ?? 15,
      isPreviewable: Boolean(l.isPreviewable),
      blocks: (l.blocks || []).map((b) => ({
        blockType: Number(b.blockType ?? 0),
        title: b.title || '',
        textContent: b.textContent || '',
        mediaUrl: b.mediaUrl || '',
      })),
    })),
  }));
}

function swapItems(list, i, j) {
  if (j < 0 || j >= list.length) return list;
  const copy = [...list];
  [copy[i], copy[j]] = [copy[j], copy[i]];
  return copy;
}

export default function CourseStudioPage() {
  const { courseId } = useParams();
  const navigate = useNavigate();
  const dispatch = useDispatch();
  const { academyId } = useSelector((s) => s.auth);

  const [courseDetail, setCourseDetail] = useState(null);
  const [selectedVersionId, setSelectedVersionId] = useState('');
  const [selectedVersionMeta, setSelectedVersionMeta] = useState(null);
  const [outcomes, setOutcomes] = useState([]);
  const [sections, setSections] = useState([]);
  const [draftSummary, setDraftSummary] = useState('');

  const [loading, setLoading] = useState(true);
  const [curriculumLoading, setCurriculumLoading] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState(null);
  const [publishConfirm, setPublishConfirm] = useState(false);
  const [archiveConfirm, setArchiveConfirm] = useState(false);

  const loadCurriculum = useCallback(
    async (versionId) => {
      if (!academyId || !courseId || !versionId) return;
      setCurriculumLoading(true);
      setError(null);
      try {
        const res = await lmsApi.getVersionCurriculum(academyId, courseId, versionId);
        setSelectedVersionMeta(res.data);
        setOutcomes(res.data.learningOutcomes || []);
        setSections(hydrateSections(res.data.sections));
      } catch (err) {
        setError(extractApiError(err));
      } finally {
        setCurriculumLoading(false);
      }
    },
    [academyId, courseId]
  );

  const loadCourse = useCallback(
    async (preferVersionId = null) => {
      if (!academyId || !courseId) return;
      setLoading(true);
      setError(null);
      try {
        const res = await lmsApi.getCourseById(academyId, courseId);
        setCourseDetail(res.data);
        const versions = res.data.versions || [];
        const target =
          (preferVersionId && versions.find((v) => v.id === preferVersionId)?.id) ||
          versions.find((v) => v.status === 0)?.id ||
          versions[0]?.id ||
          '';
        setSelectedVersionId(target);
        if (target) await loadCurriculum(target);
      } catch (err) {
        setError(extractApiError(err));
      } finally {
        setLoading(false);
      }
    },
    [academyId, courseId, loadCurriculum]
  );

  useEffect(() => {
    loadCourse();
  }, [loadCourse]);

  const handleSelectVersion = (vId) => {
    setSelectedVersionId(vId);
    loadCurriculum(vId);
  };

  const handleCreateDraft = async () => {
    setBusy(true);
    setError(null);
    try {
      const res = await lmsApi.createDraftVersion(academyId, courseId, draftSummary.trim());
      setDraftSummary('');
      dispatch(pushToast({ variant: 'success', title: 'Draft version created', message: 'You can now edit and publish this version.' }));
      await loadCourse(res.data);
    } catch (err) {
      setError(extractApiError(err));
    } finally {
      setBusy(false);
    }
  };

  const isEditable = selectedVersionMeta?.status === 0;

  // Outcomes editors
  const addOutcome = () => setOutcomes((prev) => [...prev, '']);
  const updateOutcome = (i, val) => setOutcomes((prev) => prev.map((o, idx) => (idx === i ? val : o)));
  const removeOutcome = (i) => setOutcomes((prev) => prev.filter((_, idx) => idx !== i));

  // Section editors
  const addSection = () =>
    setSections((prev) => [...prev, { title: '', summary: '', lessons: [] }]);
  const updateSection = (si, field, val) =>
    setSections((prev) => prev.map((s, i) => (i === si ? { ...s, [field]: val } : s)));
  const removeSection = (si) => setSections((prev) => prev.filter((_, i) => i !== si));
  const moveSection = (si, delta) => setSections((prev) => swapItems(prev, si, si + delta));

  // Lesson editors
  const addLesson = (si) =>
    setSections((prev) =>
      prev.map((s, i) =>
        i === si
          ? {
              ...s,
              lessons: [
                ...s.lessons,
                { title: '', summary: '', estimatedDurationMinutes: 15, isPreviewable: false, blocks: [] },
              ],
            }
          : s
      )
    );
  const updateLesson = (si, li, field, val) =>
    setSections((prev) =>
      prev.map((s, i) =>
        i === si ? { ...s, lessons: s.lessons.map((l, j) => (j === li ? { ...l, [field]: val } : l)) } : s
      )
    );
  const removeLesson = (si, li) =>
    setSections((prev) =>
      prev.map((s, i) => (i === si ? { ...s, lessons: s.lessons.filter((_, j) => j !== li) } : s))
    );
  const moveLesson = (si, li, delta) =>
    setSections((prev) =>
      prev.map((s, i) => (i === si ? { ...s, lessons: swapItems(s.lessons, li, li + delta) } : s))
    );

  // Content Block / Resource editors
  const addBlock = (si, li, blockType = 0) =>
    setSections((prev) =>
      prev.map((s, i) =>
        i === si
          ? {
              ...s,
              lessons: s.lessons.map((l, j) =>
                j === li
                  ? { ...l, blocks: [...l.blocks, { blockType, title: '', textContent: '', mediaUrl: '' }] }
                  : l
              ),
            }
          : s
      )
    );
  const updateBlock = (si, li, bi, field, val) =>
    setSections((prev) =>
      prev.map((s, i) =>
        i === si
          ? {
              ...s,
              lessons: s.lessons.map((l, j) =>
                j === li
                  ? { ...l, blocks: l.blocks.map((b, k) => (k === bi ? { ...b, [field]: val } : b)) }
                  : l
              ),
            }
          : s
      )
    );
  const removeBlock = (si, li, bi) =>
    setSections((prev) =>
      prev.map((s, i) =>
        i === si
          ? {
              ...s,
              lessons: s.lessons.map((l, j) =>
                j === li ? { ...l, blocks: l.blocks.filter((_, k) => k !== bi) } : l
              ),
            }
          : s
      )
    );

  const handleSave = async () => {
    if (!selectedVersionId) return;
    setBusy(true);
    setError(null);
    try {
      await lmsApi.updateDraftCurriculum(academyId, courseId, selectedVersionId, {
        learningOutcomes: outcomes.map((o) => o.trim()).filter(Boolean),
        sections: sections.map((s) => ({
          title: s.title.trim(),
          summary: s.summary?.trim() || null,
          lessons: s.lessons.map((l) => ({
            title: l.title.trim(),
            summary: l.summary?.trim() || null,
            estimatedDurationMinutes: Number(l.estimatedDurationMinutes) || null,
            isPreviewable: Boolean(l.isPreviewable),
            blocks: l.blocks.map((b) => ({
              blockType: Number(b.blockType),
              title: b.title?.trim() || null,
              textContent: b.textContent?.trim() || null,
              mediaUrl: b.mediaUrl?.trim() || null,
            })),
          })),
        })),
      });
      dispatch(pushToast({ variant: 'success', title: 'Draft curriculum saved', message: 'All sections, lessons, and resources were persisted.' }));
    } catch (err) {
      setError(extractApiError(err));
    } finally {
      setBusy(false);
    }
  };

  const handlePublish = async () => {
    setPublishConfirm(false);
    setBusy(true);
    setError(null);
    try {
      await lmsApi.publishCourseVersion(academyId, courseId, selectedVersionId);
      dispatch(pushToast({ variant: 'success', title: 'Version published!', message: 'Course syllabus is now live for offerings and storefront.' }));
      await loadCourse(selectedVersionId);
    } catch (err) {
      setError(extractApiError(err));
    } finally {
      setBusy(false);
    }
  };

  const handleArchive = async () => {
    setArchiveConfirm(false);
    setBusy(true);
    try {
      await lmsApi.archiveCourse(academyId, courseId);
      dispatch(pushToast({ variant: 'warning', title: 'Course archived', message: 'Course moved to archived status.' }));
      navigate('/catalog');
    } catch (err) {
      setError(extractApiError(err));
    } finally {
      setBusy(false);
    }
  };

  if (loading) return <PageLoadingFallback />;
  if (!courseDetail) {
    return (
      <div>
        <AlertBanner error={error} />
        <Link to="/catalog" className="btn btn-light border btn-sm">Back to Catalog</Link>
      </div>
    );
  }

  const course = courseDetail.course;

  return (
    <div className="coh-page-enter">
      {/* Header & Breadcrumb */}
      <div className="d-flex flex-wrap align-items-start justify-content-between gap-3 mb-4">
        <div>
          <nav className="small text-muted mb-1">
            <Link to="/catalog" className="text-decoration-none">Course Catalog</Link>
            <span className="mx-2">/</span>
            <span className="text-dark fw-medium">{course.title}</span>
          </nav>
          <div className="d-flex flex-wrap align-items-center gap-2">
            <h4 className="fw-bold mb-0">{course.title}</h4>
            <span className={`coh-status-pill ${course.status === 1 ? 'coh-status-active' : course.status === 0 ? 'coh-status-pending' : 'coh-status-inactive'}`}>
              <span className="coh-status-dot" />
              {COURSE_STATUS[course.status]}
            </span>
          </div>
          <div className="d-flex align-items-center gap-2 mt-1 small text-muted">
            <code>{course.slug}</code>
            <CopyIdChip value={course.id} />
          </div>
        </div>

        <div className="d-flex flex-wrap gap-2">
          {course.status !== 2 && (
            <button type="button" className="btn btn-outline-danger btn-sm" onClick={() => setArchiveConfirm(true)}>
              <i className="bi bi-archive me-1" /> Archive
            </button>
          )}
          {isEditable && (
            <>
              <button type="button" className="btn btn-violet btn-sm px-3" disabled={busy} onClick={handleSave}>
                <i className="bi bi-save me-1" /> {busy ? 'Saving...' : 'Save Draft'}
              </button>
              <button type="button" className="btn btn-teal btn-sm px-3" disabled={busy} onClick={() => setPublishConfirm(true)}>
                <i className="bi bi-broadcast me-1" /> Publish v{selectedVersionMeta?.versionNumber}
              </button>
            </>
          )}
        </div>
      </div>

      {error && <AlertBanner error={error} onDismiss={() => setError(null)} />}

      <div className="row g-4">
        {/* Left: Versions Rail */}
        <div className="col-lg-3">
          <div className="coh-card overflow-hidden position-sticky" style={{ top: 82 }}>
            <div className="coh-card-header bg-light">
              <span className="small fw-bold text-uppercase text-muted">Versions</span>
            </div>
            <div>
              {(courseDetail.versions || []).map((v) => (
                <div
                  key={v.id}
                  className={`coh-role-item ${v.id === selectedVersionId ? 'selected' : ''}`}
                  onClick={() => handleSelectVersion(v.id)}
                >
                  <div className="d-flex justify-content-between align-items-center mb-1">
                    <span className="fw-semibold small">Version {v.versionNumber}</span>
                    <span className={`coh-status-pill ${v.status === 1 ? 'coh-status-active' : v.status === 0 ? 'coh-status-pending' : 'coh-status-inactive'}`}>
                      {COURSE_VERSION_STATUS[v.status]}
                    </span>
                  </div>
                  <div className="small text-muted text-truncate">
                    {v.changeSummary || 'No summary'}
                  </div>
                </div>
              ))}
            </div>
            <div className="p-3 border-top bg-light">
              <input
                className="form-control form-control-sm mb-2"
                placeholder="New draft summary..."
                value={draftSummary}
                onChange={(e) => setDraftSummary(e.target.value)}
              />
              <button type="button" className="btn btn-outline-primary btn-sm w-100" disabled={busy} onClick={handleCreateDraft}>
                <i className="bi bi-plus-lg me-1" /> New Draft Version
              </button>
            </div>
          </div>
        </div>

        {/* Main Canvas: Outcomes, Sections, Lessons & Resources */}
        <div className="col-lg-9">
          {curriculumLoading ? (
            <PageLoadingFallback />
          ) : !selectedVersionMeta ? (
            <div className="coh-card p-5 text-center text-muted small">
              Create your first draft version on the left to start authoring curriculum content.
            </div>
          ) : (
            <div className="d-flex flex-column gap-4">
              {!isEditable && (
                <div className="alert alert-info small mb-0 d-flex align-items-center justify-content-between flex-wrap gap-2">
                  <span>
                    <i className="bi bi-lock me-2" />
                    Version {selectedVersionMeta.versionNumber} is published and immutable. Create a new Draft version to make edits.
                  </span>
                  <button type="button" className="btn btn-primary btn-sm" onClick={handleCreateDraft}>
                    Create New Draft
                  </button>
                </div>
              )}

              {/* Learning Outcomes */}
              <div className="coh-card p-4">
                <div className="d-flex align-items-center justify-content-between mb-3">
                  <h6 className="fw-bold mb-0">Learning Outcomes ({outcomes.length})</h6>
                  {isEditable && (
                    <button type="button" className="btn btn-light border btn-sm" onClick={addOutcome}>
                      <i className="bi bi-plus-lg me-1" /> Add Outcome
                    </button>
                  )}
                </div>
                {outcomes.length === 0 ? (
                  <div className="small text-muted">No learning outcomes added yet.</div>
                ) : (
                  <div className="d-flex flex-column gap-2">
                    {outcomes.map((o, i) => (
                      <div key={i} className="input-group input-group-sm">
                        <span className="input-group-text bg-white text-success"><i className="bi bi-check2" /></span>
                        <input
                          className="form-control"
                          value={o}
                          disabled={!isEditable}
                          placeholder="What learners will achieve..."
                          onChange={(e) => updateOutcome(i, e.target.value)}
                        />
                        {isEditable && (
                          <button type="button" className="btn btn-outline-danger" onClick={() => removeOutcome(i)}>
                            <i className="bi bi-x" />
                          </button>
                        )}
                      </div>
                    ))}
                  </div>
                )}
              </div>

              {/* Curriculum Sections & Lessons */}
              <div className="coh-card p-4">
                <div className="d-flex align-items-center justify-content-between mb-3">
                  <h6 className="fw-bold mb-0">Curriculum Sections &amp; Resources ({sections.length})</h6>
                  {isEditable && (
                    <button type="button" className="btn btn-violet btn-sm" onClick={addSection}>
                      <i className="bi bi-plus-lg me-1" /> Add Section
                    </button>
                  )}
                </div>

                {sections.length === 0 ? (
                  <div className="small text-muted">No sections authored yet.</div>
                ) : (
                  <div className="d-flex flex-column gap-3">
                    {sections.map((sec, si) => (
                      <div key={si} className="border rounded-3 p-3 bg-light">
                        <div className="d-flex flex-wrap gap-2 mb-2">
                          <input
                            className="form-control form-control-sm fw-bold flex-grow-1"
                            placeholder={`Section ${si + 1} title`}
                            value={sec.title}
                            disabled={!isEditable}
                            onChange={(e) => updateSection(si, 'title', e.target.value)}
                          />
                          {isEditable && (
                            <div className="btn-group btn-group-sm">
                              <button type="button" className="btn btn-light border" onClick={() => moveSection(si, -1)} disabled={si === 0} title="Move up">
                                <i className="bi bi-arrow-up" />
                              </button>
                              <button type="button" className="btn btn-light border" onClick={() => moveSection(si, 1)} disabled={si === sections.length - 1} title="Move down">
                                <i className="bi bi-arrow-down" />
                              </button>
                              <button type="button" className="btn btn-outline-danger" onClick={() => removeSection(si)} title="Remove section">
                                <i className="bi bi-trash" />
                              </button>
                            </div>
                          )}
                        </div>
                        <input
                          className="form-control form-control-sm mb-3"
                          placeholder="Section summary (optional)"
                          value={sec.summary}
                          disabled={!isEditable}
                          onChange={(e) => updateSection(si, 'summary', e.target.value)}
                        />

                        {/* Lessons */}
                        <div className="d-flex flex-column gap-2 ms-md-3">
                          {sec.lessons.map((les, li) => (
                            <div key={li} className="bg-white border rounded-3 p-3">
                              <div className="d-flex flex-wrap gap-2 align-items-center mb-2">
                                <input
                                  className="form-control form-control-sm fw-semibold flex-grow-1"
                                  placeholder={`Lesson ${li + 1} title`}
                                  value={les.title}
                                  disabled={!isEditable}
                                  onChange={(e) => updateLesson(si, li, 'title', e.target.value)}
                                />
                                <input
                                  type="number"
                                  min="1"
                                  className="form-control form-control-sm"
                                  style={{ width: 78 }}
                                  title="Duration (minutes)"
                                  value={les.estimatedDurationMinutes}
                                  disabled={!isEditable}
                                  onChange={(e) => updateLesson(si, li, 'estimatedDurationMinutes', e.target.value)}
                                />
                                <div className="form-check form-switch m-0 small">
                                  <input
                                    id={`prev-${si}-${li}`}
                                    type="checkbox"
                                    className="form-check-input"
                                    checked={les.isPreviewable}
                                    disabled={!isEditable}
                                    onChange={(e) => updateLesson(si, li, 'isPreviewable', e.target.checked)}
                                  />
                                  <label htmlFor={`prev-${si}-${li}`} className="form-check-label">Free Preview</label>
                                </div>
                                {isEditable && (
                                  <div className="btn-group btn-group-sm">
                                    <button type="button" className="btn btn-light border" onClick={() => moveLesson(si, li, -1)} disabled={li === 0}><i className="bi bi-arrow-up" /></button>
                                    <button type="button" className="btn btn-light border" onClick={() => moveLesson(si, li, 1)} disabled={li === sec.lessons.length - 1}><i className="bi bi-arrow-down" /></button>
                                    <button type="button" className="btn btn-outline-danger" onClick={() => removeLesson(si, li)}><i className="bi bi-x" /></button>
                                  </div>
                                )}
                              </div>

                              {/* Content Blocks / Resources */}
                              <div className="d-flex flex-column gap-2 mt-2">
                                {les.blocks.map((blk, bi) => (
                                  <div key={bi} className="p-2 rounded border bg-light row g-2 align-items-center">
                                    <div className="col-md-3">
                                      <select
                                        className="form-select form-select-sm"
                                        value={blk.blockType}
                                        disabled={!isEditable}
                                        onChange={(e) => updateBlock(si, li, bi, 'blockType', Number(e.target.value))}
                                      >
                                        {Object.entries(CONTENT_BLOCK_TYPE).map(([k, v]) => (
                                          <option key={k} value={k}>{v}</option>
                                        ))}
                                      </select>
                                    </div>
                                    <div className="col-md-3">
                                      <input
                                        className="form-control form-control-sm"
                                        placeholder="Block / Resource title"
                                        value={blk.title}
                                        disabled={!isEditable}
                                        onChange={(e) => updateBlock(si, li, bi, 'title', e.target.value)}
                                      />
                                    </div>
                                    <div className={isEditable ? 'col-md-5' : 'col-md-6'}>
                                      {blk.blockType === 0 ? (
                                        <textarea
                                          rows="1"
                                          className="form-control form-control-sm"
                                          placeholder="Rich text lesson content..."
                                          value={blk.textContent}
                                          disabled={!isEditable}
                                          onChange={(e) => updateBlock(si, li, bi, 'textContent', e.target.value)}
                                        />
                                      ) : (
                                        <input
                                          className="form-control form-control-sm font-mono"
                                          placeholder="https://... (Video, PDF, Slide, Link)"
                                          value={blk.mediaUrl}
                                          disabled={!isEditable}
                                          onChange={(e) => updateBlock(si, li, bi, 'mediaUrl', e.target.value)}
                                        />
                                      )}
                                    </div>
                                    {isEditable && (
                                      <div className="col-md-1 text-end">
                                        <button type="button" className="btn btn-sm btn-link text-danger p-0" onClick={() => removeBlock(si, li, bi)}>
                                          <i className="bi bi-trash" />
                                        </button>
                                      </div>
                                    )}
                                  </div>
                                ))}

                                {isEditable && (
                                  <div className="d-flex flex-wrap gap-1">
                                    <button type="button" className="btn btn-light border btn-sm py-0" onClick={() => addBlock(si, li, 0)}>+ Text</button>
                                    <button type="button" className="btn btn-light border btn-sm py-0" onClick={() => addBlock(si, li, 1)}>+ Video</button>
                                    <button type="button" className="btn btn-light border btn-sm py-0" onClick={() => addBlock(si, li, 2)}>+ Document</button>
                                    <button type="button" className="btn btn-light border btn-sm py-0" onClick={() => addBlock(si, li, 3)}>+ Link</button>
                                    <button type="button" className="btn btn-light border btn-sm py-0" onClick={() => addBlock(si, li, 4)}>+ Asset</button>
                                  </div>
                                )}
                              </div>
                            </div>
                          ))}

                          {isEditable && (
                            <button type="button" className="btn btn-outline-primary btn-sm align-self-start" onClick={() => addLesson(si)}>
                              <i className="bi bi-plus-circle me-1" /> Add Lesson
                            </button>
                          )}
                        </div>
                      </div>
                    ))}
                  </div>
                )}
              </div>
            </div>
          )}
        </div>
      </div>

      <ConfirmModal
        open={publishConfirm}
        title={`Publish Version ${selectedVersionMeta?.versionNumber}?`}
        message="Remember to save your draft first. Publishing freezes this syllabus version and makes it available to branch offerings."
        confirmLabel="Publish Version"
        confirmVariant="success"
        onCancel={() => setPublishConfirm(false)}
        onConfirm={handlePublish}
      />

      <ConfirmModal
        open={archiveConfirm}
        title={`Archive '${course.title}'?`}
        message="Archived courses are hidden from public storefronts."
        confirmLabel="Archive Course"
        confirmVariant="danger"
        onCancel={() => setArchiveConfirm(false)}
        onConfirm={handleArchive}
      />
    </div>
  );
}
