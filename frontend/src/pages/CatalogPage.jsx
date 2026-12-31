import React, { useEffect, useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import { useDispatch, useSelector } from 'react-redux';
import { fetchCatalogThunk } from '../features/lms/lmsSlice';
import { pushToast } from '../features/ui/uiSlice';
import { lmsApi } from '../api/lmsApi';
import { extractApiError } from '../api/axiosClient';
import {
  CONTENT_BLOCK_TYPE,
  COURSE_DIFFICULTY,
  COURSE_STATUS,
  COURSE_VERSION_STATUS,
  COURSE_VISIBILITY,
} from '../constants/iamConstants';
import AlertBanner from '../components/common/AlertBanner';
import AppModal from '../components/common/AppModal';
import DetailDrawer from '../components/common/DetailDrawer';
import ConfirmModal from '../components/common/ConfirmModal';
import EmptyState from '../components/common/EmptyState';
import CopyIdChip from '../components/common/CopyIdChip';
import { SkeletonCards } from '../components/common/SkeletonLoader';

const slugify = (s) =>
  s
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, '-')
    .replace(/^-|-$/g, '');

export default function CatalogPage() {
  const dispatch = useDispatch();
  const { academyId } = useSelector((s) => s.auth);
  const { categories, courses, loading, error } = useSelector((s) => s.lms);

  const [search, setSearch] = useState('');
  const [categoryFilter, setCategoryFilter] = useState('ALL');
  const [localError, setLocalError] = useState(null);
  const [busy, setBusy] = useState(false);
  const [lastCreatedId, setLastCreatedId] = useState(null);

  // Create Category modal
  const [catOpen, setCatOpen] = useState(false);
  const [catName, setCatName] = useState('');
  const [catSlug, setCatSlug] = useState('');
  const [catDesc, setCatDesc] = useState('');

  // Create Course modal
  const [courseOpen, setCourseOpen] = useState(false);
  const [cTitle, setCTitle] = useState('');
  const [cSlug, setCSlug] = useState('');
  const [cSummary, setCSummary] = useState('');
  const [cDesc, setCDesc] = useState('');
  const [cCatId, setCCatId] = useState('');
  const [cDifficulty, setCDifficulty] = useState(0);
  const [cVisibility, setCVisibility] = useState(0);
  const [cLang, setCLang] = useState('en');

  // Course Authoring Studio Drawer
  const [studioCourse, setStudioCourse] = useState(null); // CourseDetailDto
  const [draftSummary, setDraftSummary] = useState('');
  const [activeVersionId, setActiveVersionId] = useState('');
  const [outcomesText, setOutcomesText] = useState('');
  const [sections, setSections] = useState([]);
  const [archiveTarget, setArchiveTarget] = useState(null);
  const [publishTarget, setPublishTarget] = useState(null);

  useEffect(() => {
    if (academyId) dispatch(fetchCatalogThunk());
  }, [academyId, dispatch]);

  const catMap = useMemo(() => new Map(categories.map((c) => [c.id, c])), [categories]);

  const filtered = useMemo(() => {
    const q = search.trim().toLowerCase();
    return courses.filter((c) => {
      if (categoryFilter !== 'ALL' && c.categoryId !== categoryFilter) return false;
      if (!q) return true;
      return `${c.title} ${c.slug} ${c.summary || ''}`.toLowerCase().includes(q);
    });
  }, [courses, search, categoryFilter]);

  const openCourseStudio = async (courseId) => {
    setLocalError(null);
    setBusy(true);
    try {
      const res = await lmsApi.getCourseById(academyId, courseId);
      setStudioCourse(res.data);
      const draft = res.data.versions?.find((v) => v.status === 0);
      setActiveVersionId(draft?.id || res.data.versions?.[0]?.id || '');
      setOutcomesText('');
      setSections([]);
    } catch (err) {
      setLocalError(extractApiError(err));
    } finally {
      setBusy(false);
    }
  };

  const handleCreateCategory = async (e) => {
    e.preventDefault();
    setBusy(true);
    setLocalError(null);
    try {
      await lmsApi.createCategory(academyId, {
        name: catName.trim(),
        slug: (catSlug || slugify(catName)).trim(),
        description: catDesc.trim() || null,
        parentCategoryId: null,
        sortOrder: categories.length + 1,
      });
      setCatOpen(false);
      setCatName('');
      setCatSlug('');
      setCatDesc('');
      dispatch(pushToast({ variant: 'success', title: 'Category created', message: 'Catalog updated.' }));
      dispatch(fetchCatalogThunk());
    } catch (err) {
      setLocalError(extractApiError(err));
    } finally {
      setBusy(false);
    }
  };

  const handleCreateCourse = async (e) => {
    e.preventDefault();
    setBusy(true);
    setLocalError(null);
    try {
      const res = await lmsApi.createCourse(academyId, {
        title: cTitle.trim(),
        slug: (cSlug || slugify(cTitle)).trim(),
        summary: cSummary.trim() || null,
        description: cDesc.trim() || null,
        thumbnailUrl: null,
        categoryId: cCatId || null,
        difficultyLevel: Number(cDifficulty),
        languageCode: cLang.trim() || 'en',
        visibility: Number(cVisibility),
      });
      setLastCreatedId(res.data);
      setCourseOpen(false);
      setCTitle('');
      setCSlug('');
      setCSummary('');
      setCDesc('');
      dispatch(pushToast({ variant: 'success', title: 'Course created', message: 'Open it to author a draft syllabus.' }));
      await dispatch(fetchCatalogThunk());
      openCourseStudio(res.data);
    } catch (err) {
      setLocalError(extractApiError(err));
    } finally {
      setBusy(false);
    }
  };

  const handleCreateDraftVersion = async () => {
    if (!studioCourse) return;
    setBusy(true);
    setLocalError(null);
    try {
      const res = await lmsApi.createDraftVersion(academyId, studioCourse.course.id, draftSummary.trim());
      setDraftSummary('');
      dispatch(pushToast({ variant: 'success', title: 'Draft version created', message: 'Add sections and lessons below.' }));
      await openCourseStudio(studioCourse.course.id);
      setActiveVersionId(res.data);
    } catch (err) {
      setLocalError(extractApiError(err));
    } finally {
      setBusy(false);
    }
  };

  // Curriculum Builder helpers
  const addSection = () =>
    setSections((prev) => [...prev, { title: '', summary: '', lessons: [{ title: '', summary: '', estimatedDurationMinutes: 15, isPreviewable: false, blocks: [{ blockType: 0, title: '', textContent: '', mediaUrl: '' }] }] }]);

  const updateSection = (si, field, value) =>
    setSections((prev) => prev.map((s, i) => (i === si ? { ...s, [field]: value } : s)));

  const removeSection = (si) => setSections((prev) => prev.filter((_, i) => i !== si));

  const addLesson = (si) =>
    setSections((prev) =>
      prev.map((s, i) =>
        i === si
          ? { ...s, lessons: [...s.lessons, { title: '', summary: '', estimatedDurationMinutes: 15, isPreviewable: false, blocks: [{ blockType: 0, title: '', textContent: '', mediaUrl: '' }] }] }
          : s
      )
    );

  const updateLesson = (si, li, field, value) =>
    setSections((prev) =>
      prev.map((s, i) =>
        i === si ? { ...s, lessons: s.lessons.map((l, j) => (j === li ? { ...l, [field]: value } : l)) } : s
      )
    );

  const removeLesson = (si, li) =>
    setSections((prev) =>
      prev.map((s, i) => (i === si ? { ...s, lessons: s.lessons.filter((_, j) => j !== li) } : s))
    );

  const updateBlock = (si, li, bi, field, value) =>
    setSections((prev) =>
      prev.map((s, i) =>
        i === si
          ? {
              ...s,
              lessons: s.lessons.map((l, j) =>
                j === li ? { ...l, blocks: l.blocks.map((b, k) => (k === bi ? { ...b, [field]: value } : b)) } : l
              ),
            }
          : s
      )
    );

  const handleSaveCurriculum = async () => {
    if (!studioCourse || !activeVersionId) return;
    setBusy(true);
    setLocalError(null);
    try {
      const learningOutcomes = outcomesText
        .split('\n')
        .map((x) => x.trim())
        .filter(Boolean);

      const formattedSections = sections.map((s) => ({
        title: s.title.trim(),
        summary: s.summary?.trim() || null,
        lessons: s.lessons.map((l) => ({
          title: l.title.trim(),
          summary: l.summary?.trim() || null,
          estimatedDurationMinutes: Number(l.estimatedDurationMinutes) || null,
          isPreviewable: Boolean(l.isPreviewable),
          blocks: l.blocks
            .filter((b) => b.title?.trim() || b.textContent?.trim() || b.mediaUrl?.trim())
            .map((b) => ({
              blockType: Number(b.blockType),
              title: b.title?.trim() || null,
              textContent: b.textContent?.trim() || null,
              mediaUrl: b.mediaUrl?.trim() || null,
            })),
        })),
      }));

      await lmsApi.updateDraftCurriculum(academyId, studioCourse.course.id, activeVersionId, {
        learningOutcomes,
        sections: formattedSections,
      });
      dispatch(pushToast({ variant: 'success', title: 'Curriculum saved', message: 'Draft syllabus updated successfully.' }));
    } catch (err) {
      setLocalError(extractApiError(err));
    } finally {
      setBusy(false);
    }
  };

  const handlePublishVersion = async () => {
    if (!publishTarget) return;
    const { courseId, versionId } = publishTarget;
    setPublishTarget(null);
    setBusy(true);
    try {
      await lmsApi.publishCourseVersion(academyId, courseId, versionId);
      dispatch(pushToast({ variant: 'success', title: 'Course version published', message: 'Now available for branch offerings and storefront.' }));
      await dispatch(fetchCatalogThunk());
      await openCourseStudio(courseId);
    } catch (err) {
      setLocalError(extractApiError(err));
    } finally {
      setBusy(false);
    }
  };

  const handleArchiveCourse = async () => {
    if (!archiveTarget) return;
    const id = archiveTarget.id;
    setArchiveTarget(null);
    setBusy(true);
    try {
      await lmsApi.archiveCourse(academyId, id);
      dispatch(pushToast({ variant: 'warning', title: 'Course archived', message: 'Removed from active catalog.' }));
      setStudioCourse(null);
      await dispatch(fetchCatalogThunk());
    } catch (err) {
      setLocalError(extractApiError(err));
    } finally {
      setBusy(false);
    }
  };

  const selectedVersion = studioCourse?.versions?.find((v) => v.id === activeVersionId) || null;

  return (
    <div>
      <div className="d-flex flex-wrap align-items-center justify-content-between gap-3 mb-4">
        <div>
          <h4 className="fw-bold mb-1">Course Catalog &amp; Curriculum Studio</h4>
          <p className="text-muted small mb-0">
            Organize categories, create versioned courses, build sections and lessons, and publish syllabi.
          </p>
        </div>
        <div className="d-flex flex-wrap gap-2">
          <button type="button" className="btn btn-light border btn-sm" onClick={() => setCatOpen(true)}>
            <i className="bi bi-folder-plus me-1" /> New Category
          </button>
          <button type="button" className="btn btn-violet btn-sm px-3" onClick={() => setCourseOpen(true)}>
            <i className="bi bi-journal-plus me-1" /> Create Course
          </button>
        </div>
      </div>

      {(error || localError) && <AlertBanner error={localError || error} onDismiss={() => setLocalError(null)} />}

      {/* Categories Filter Bar + Search */}
      <div className="d-flex flex-wrap align-items-center justify-content-between gap-2 mb-4">
        <div className="d-flex flex-wrap gap-1">
          <button
            type="button"
            className={`btn btn-sm ${categoryFilter === 'ALL' ? 'btn-dark' : 'btn-light border text-secondary'}`}
            onClick={() => setCategoryFilter('ALL')}
          >
            All Categories <span className="opacity-75 ms-1">{courses.length}</span>
          </button>
          {categories.map((cat) => (
            <button
              key={cat.id}
              type="button"
              className={`btn btn-sm ${categoryFilter === cat.id ? 'btn-violet' : 'btn-light border text-secondary'}`}
              onClick={() => setCategoryFilter(cat.id)}
            >
              {cat.name}
            </button>
          ))}
        </div>

        <div className="input-group input-group-sm" style={{ maxWidth: 280 }}>
          <span className="input-group-text bg-white border-end-0 text-muted"><i className="bi bi-search" /></span>
          <input
            type="search"
            className="form-control border-start-0"
            placeholder="Search courses..."
            value={search}
            onChange={(e) => setSearch(e.target.value)}
          />
        </div>
      </div>

      {/* Course Grid */}
      {loading && courses.length === 0 ? (
        <SkeletonCards count={6} />
      ) : filtered.length === 0 ? (
        <div className="coh-card">
          <EmptyState
            icon="bi-journal-bookmark"
            tone="violet"
            title="No courses found"
            description="Create your first course and design its curriculum using versioned drafts."
            actionLabel="Create Course"
            onAction={() => setCourseOpen(true)}
          />
        </div>
      ) : (
        <div className="row g-3 coh-stagger">
          {filtered.map((c) => {
            const diffLabel = COURSE_DIFFICULTY[c.difficultyLevel] || 'All Levels';
            const bannerClass = c.difficultyLevel === 0 ? 'beginner' : c.difficultyLevel === 1 ? 'intermediate' : c.difficultyLevel === 2 ? 'advanced' : '';
            const statusLabel = COURSE_STATUS[c.status] || String(c.status);
            const cat = catMap.get(c.categoryId);

            return (
              <div key={c.id} className="col-md-6 col-xl-4">
                <div className={`coh-course-card ${c.id === lastCreatedId ? 'coh-arise' : ''}`}>
                  <div className={`coh-course-banner ${bannerClass}`}>
                    <span className="badge" style={{ background: 'rgba(255,255,255,0.2)', color: '#fff' }}>
                      {diffLabel}
                    </span>
                    <span className={`coh-status-pill ${c.status === 1 ? 'coh-status-active' : c.status === 0 ? 'coh-status-pending' : 'coh-status-inactive'}`}>
                      <span className="coh-status-dot" />
                      {statusLabel}
                    </span>
                  </div>
                  <div className="p-3 d-flex flex-column flex-grow-1">
                    <div className="d-flex align-items-center justify-content-between gap-2 mb-1">
                      <span className="small text-muted fw-medium">{cat?.name || 'General'}</span>
                      <span className="small text-muted">{COURSE_VISIBILITY[c.visibility]}</span>
                    </div>
                    <h6 className="fw-bold mb-1">{c.title}</h6>
                    <p className="small text-secondary flex-grow-1 mb-3">
                      {c.summary || 'No summary provided yet.'}
                    </p>
                    <div className="d-flex align-items-center justify-content-between pt-2 border-top">
                      <code className="small text-muted text-truncate" style={{ maxWidth: 160 }}>{c.slug}</code>
                      <Link
                        to={`/catalog/${c.id}`}
                        className="btn btn-light border btn-sm"
                      >
                        <i className="bi bi-pencil-square me-1" /> Open Studio
                      </Link>
                    </div>
                  </div>
                </div>
              </div>
            );
          })}
        </div>
      )}

      {/* Create Category Modal */}
      <AppModal open={catOpen} title="Create Course Category" onClose={() => setCatOpen(false)} size="sm">
        <form onSubmit={handleCreateCategory}>
          <div className="mb-3">
            <label className="form-label small fw-semibold">Category Name</label>
            <input
              className="form-control form-control-sm"
              value={catName}
              onChange={(e) => {
                setCatName(e.target.value);
                setCatSlug(slugify(e.target.value));
              }}
              required
            />
          </div>
          <div className="mb-3">
            <label className="form-label small fw-semibold">Slug</label>
            <input className="form-control form-control-sm font-mono" value={catSlug} onChange={(e) => setCatSlug(e.target.value)} required />
          </div>
          <div className="mb-4">
            <label className="form-label small fw-semibold">Description (optional)</label>
            <textarea rows="2" className="form-control form-control-sm" value={catDesc} onChange={(e) => setCatDesc(e.target.value)} />
          </div>
          <div className="d-flex justify-content-end gap-2">
            <button type="button" className="btn btn-light border btn-sm" onClick={() => setCatOpen(false)}>Cancel</button>
            <button type="submit" className="btn btn-violet btn-sm px-3" disabled={busy}>Create</button>
          </div>
        </form>
      </AppModal>

      {/* Create Course Modal */}
      <AppModal open={courseOpen} title="Create New Course" onClose={() => setCourseOpen(false)}>
        <form onSubmit={handleCreateCourse}>
          <div className="mb-3">
            <label className="form-label small fw-semibold">Course Title</label>
            <input
              className="form-control form-control-sm"
              value={cTitle}
              onChange={(e) => {
                setCTitle(e.target.value);
                setCSlug(slugify(e.target.value));
              }}
              required
            />
          </div>
          <div className="row g-2 mb-3">
            <div className="col-6">
              <label className="form-label small fw-semibold">URL Slug</label>
              <input className="form-control form-control-sm font-mono" value={cSlug} onChange={(e) => setCSlug(e.target.value)} required />
            </div>
            <div className="col-6">
              <label className="form-label small fw-semibold">Category</label>
              <select className="form-select form-select-sm" value={cCatId} onChange={(e) => setCCatId(e.target.value)}>
                <option value="">Uncategorized</option>
                {categories.map((cat) => (
                  <option key={cat.id} value={cat.id}>{cat.name}</option>
                ))}
              </select>
            </div>
          </div>
          <div className="row g-2 mb-3">
            <div className="col-4">
              <label className="form-label small fw-semibold">Difficulty</label>
              <select className="form-select form-select-sm" value={cDifficulty} onChange={(e) => setCDifficulty(Number(e.target.value))}>
                {Object.entries(COURSE_DIFFICULTY).map(([k, v]) => <option key={k} value={k}>{v}</option>)}
              </select>
            </div>
            <div className="col-4">
              <label className="form-label small fw-semibold">Visibility</label>
              <select className="form-select form-select-sm" value={cVisibility} onChange={(e) => setCVisibility(Number(e.target.value))}>
                {Object.entries(COURSE_VISIBILITY).map(([k, v]) => <option key={k} value={k}>{v}</option>)}
              </select>
            </div>
            <div className="col-4">
              <label className="form-label small fw-semibold">Language</label>
              <input className="form-control form-control-sm font-mono" value={cLang} onChange={(e) => setCLang(e.target.value)} />
            </div>
          </div>
          <div className="mb-3">
            <label className="form-label small fw-semibold">Short Summary</label>
            <input className="form-control form-control-sm" value={cSummary} onChange={(e) => setCSummary(e.target.value)} />
          </div>
          <div className="mb-4">
            <label className="form-label small fw-semibold">Full Description</label>
            <textarea rows="3" className="form-control form-control-sm" value={cDesc} onChange={(e) => setCDesc(e.target.value)} />
          </div>
          <div className="d-flex justify-content-end gap-2">
            <button type="button" className="btn btn-light border btn-sm" onClick={() => setCourseOpen(false)}>Cancel</button>
            <button type="submit" className="btn btn-violet btn-sm px-3" disabled={busy}>Create Course</button>
          </div>
        </form>
      </AppModal>

      {/* Curriculum Authoring Studio Drawer */}
      <DetailDrawer
        open={Boolean(studioCourse)}
        title={studioCourse?.course?.title || ''}
        subtitle={studioCourse?.course?.slug}
        onClose={() => setStudioCourse(null)}
      >
        {studioCourse && (
          <div className="d-flex flex-column gap-4">
            <div className="d-flex flex-wrap align-items-center justify-content-between gap-2 pb-3 border-bottom">
              <CopyIdChip value={studioCourse.course.id} full />
              {studioCourse.course.status !== 2 && (
                <button
                  type="button"
                  className="btn btn-outline-danger btn-sm"
                  onClick={() => setArchiveTarget(studioCourse.course)}
                >
                  <i className="bi bi-archive me-1" /> Archive Course
                </button>
              )}
            </div>

            {/* Versions Management */}
            <div className="coh-card p-3">
              <div className="d-flex align-items-center justify-content-between mb-2">
                <span className="small fw-bold text-uppercase text-muted">Course Versions</span>
                <span className="small text-muted">{studioCourse.versions?.length || 0} total</span>
              </div>
              <div className="d-flex flex-column gap-2 mb-3">
                {(studioCourse.versions || []).map((v) => (
                  <div
                    key={v.id}
                    className={`p-2 px-3 rounded border d-flex align-items-center justify-content-between gap-2 ${activeVersionId === v.id ? 'border-primary bg-primary bg-opacity-10' : 'bg-white'}`}
                    style={{ cursor: 'pointer' }}
                    onClick={() => setActiveVersionId(v.id)}
                  >
                    <div>
                      <div className="fw-semibold small">Version {v.versionNumber}</div>
                      <div className="text-muted" style={{ fontSize: '0.73rem' }}>
                        {v.changeSummary || 'No summary'}
                      </div>
                    </div>
                    <div className="d-flex align-items-center gap-2">
                      <span className={`coh-status-pill ${v.status === 1 ? 'coh-status-active' : v.status === 0 ? 'coh-status-pending' : 'coh-status-inactive'}`}>
                        {COURSE_VERSION_STATUS[v.status]}
                      </span>
                      {v.status === 0 && (
                        <button
                          type="button"
                          className="btn btn-success btn-sm py-0 px-2"
                          onClick={(e) => {
                            e.stopPropagation();
                            setPublishTarget({ courseId: studioCourse.course.id, versionId: v.id, num: v.versionNumber });
                          }}
                        >
                          Publish
                        </button>
                      )}
                    </div>
                  </div>
                ))}
              </div>
              <div className="input-group input-group-sm">
                <input
                  className="form-control"
                  placeholder="New draft summary (e.g. Initial release)..."
                  value={draftSummary}
                  onChange={(e) => setDraftSummary(e.target.value)}
                />
                <button type="button" className="btn btn-outline-primary" onClick={handleCreateDraftVersion} disabled={busy}>
                  <i className="bi bi-plus-lg me-1" /> New Draft
                </button>
              </div>
            </div>

            {/* Interactive Draft Curriculum Builder */}
            {selectedVersion?.status === 0 && (
              <div className="coh-card p-3">
                <div className="d-flex align-items-center justify-content-between mb-3">
                  <span className="small fw-bold text-uppercase text-muted">
                    Curriculum Builder — Draft v{selectedVersion.versionNumber}
                  </span>
                  <button type="button" className="btn btn-outline-primary btn-sm" onClick={addSection}>
                    <i className="bi bi-plus-lg me-1" /> Add Section
                  </button>
                </div>

                <div className="mb-3">
                  <label className="form-label small fw-semibold">Learning Outcomes (one per line)</label>
                  <textarea
                    rows="2"
                    className="form-control form-control-sm"
                    placeholder="Understand clean architecture..."
                    value={outcomesText}
                    onChange={(e) => setOutcomesText(e.target.value)}
                  />
                </div>

                {sections.map((sec, si) => (
                  <div key={si} className="border rounded-3 p-3 bg-light mb-3 coh-arise">
                    <div className="d-flex gap-2 mb-2">
                      <input
                        className="form-control form-control-sm fw-semibold"
                        placeholder={`Section ${si + 1} title`}
                        value={sec.title}
                        onChange={(e) => updateSection(si, 'title', e.target.value)}
                      />
                      <button type="button" className="btn btn-outline-danger btn-sm" onClick={() => removeSection(si)}>
                        <i className="bi bi-trash" />
                      </button>
                    </div>

                    {sec.lessons.map((les, li) => (
                      <div key={li} className="bg-white border rounded p-2 mb-2">
                        <div className="d-flex gap-2 mb-2">
                          <input
                            className="form-control form-control-sm"
                            placeholder={`Lesson ${li + 1} title`}
                            value={les.title}
                            onChange={(e) => updateLesson(si, li, 'title', e.target.value)}
                          />
                          <input
                            type="number"
                            className="form-control form-control-sm"
                            style={{ maxWidth: 80 }}
                            title="Duration (minutes)"
                            value={les.estimatedDurationMinutes}
                            onChange={(e) => updateLesson(si, li, 'estimatedDurationMinutes', e.target.value)}
                          />
                          <button type="button" className="btn btn-light border btn-sm text-danger" onClick={() => removeLesson(si, li)}>
                            <i className="bi bi-x" />
                          </button>
                        </div>
                        {les.blocks.map((blk, bi) => (
                          <div key={bi} className="row g-1">
                            <div className="col-4">
                              <select
                                className="form-select form-select-sm"
                                value={blk.blockType}
                                onChange={(e) => updateBlock(si, li, bi, 'blockType', Number(e.target.value))}
                              >
                                {Object.entries(CONTENT_BLOCK_TYPE).map(([k, v]) => <option key={k} value={k}>{v}</option>)}
                              </select>
                            </div>
                            <div className="col-8">
                              <input
                                className="form-control form-control-sm"
                                placeholder={blk.blockType === 0 ? 'Text content...' : 'Media / Link URL...'}
                                value={blk.blockType === 0 ? blk.textContent : blk.mediaUrl}
                                onChange={(e) =>
                                  updateBlock(si, li, bi, blk.blockType === 0 ? 'textContent' : 'mediaUrl', e.target.value)
                                }
                              />
                            </div>
                          </div>
                        ))}
                      </div>
                    ))}
                    <button type="button" className="btn btn-link btn-sm p-0 text-decoration-none" onClick={() => addLesson(si)}>
                      <i className="bi bi-plus-circle me-1" /> Add Lesson
                    </button>
                  </div>
                ))}

                <button
                  type="button"
                  className="btn btn-violet btn-sm w-100"
                  disabled={busy || sections.length === 0}
                  onClick={handleSaveCurriculum}
                >
                  <i className="bi bi-save me-1" /> Save Draft Curriculum
                </button>
              </div>
            )}
          </div>
        )}
      </DetailDrawer>

      <ConfirmModal
        open={Boolean(publishTarget)}
        title={`Publish Version ${publishTarget?.num}?`}
        message="Publishing freezes this version's syllabus and makes it selectable for branch offerings."
        confirmLabel="Publish Version"
        confirmVariant="success"
        onCancel={() => setPublishTarget(null)}
        onConfirm={handlePublishVersion}
      />

      <ConfirmModal
        open={Boolean(archiveTarget)}
        title={`Archive '${archiveTarget?.title}'?`}
        message="Archived courses are hidden from public storefronts and cannot accept new offerings."
        confirmLabel="Archive"
        confirmVariant="danger"
        onCancel={() => setArchiveTarget(null)}
        onConfirm={handleArchiveCourse}
      />
    </div>
  );
}
