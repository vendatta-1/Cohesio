import React, { useEffect, useMemo, useState } from 'react';
import { useDispatch, useSelector } from 'react-redux';
import { fetchCatalogThunk, fetchOfferingsThunk, fetchPeopleDirectoryThunk } from '../features/lms/lmsSlice';
import { fetchUsersAndMembershipsThunk } from '../features/users/usersSlice';
import { pushToast } from '../features/ui/uiSlice';
import { lmsApi } from '../api/lmsApi';
import { extractApiError } from '../api/axiosClient';
import {
  BRANCH_AVAILABILITY_STATUS,
  ENROLLMENT_STATUS,
  OFFERING_DELIVERY_MODE,
  OFFERING_STATUS,
} from '../constants/iamConstants';
import AlertBanner from '../components/common/AlertBanner';
import AppModal from '../components/common/AppModal';
import DetailDrawer from '../components/common/DetailDrawer';
import CopyIdChip from '../components/common/CopyIdChip';
import EmptyState from '../components/common/EmptyState';
import { SkeletonTable } from '../components/common/SkeletonLoader';
import { formatUtc } from '../utils/formatters';

export default function OfferingsPage() {
  const dispatch = useDispatch();
  const { academyId } = useSelector((s) => s.auth);
  const { offerings, branches, availabilities, courses, peopleDirectory, loading, error } = useSelector((s) => s.lms);
  const { items: accounts } = useSelector((s) => s.users);

  const [tab, setTab] = useState('offerings'); // offerings | availability
  const [branchFilter, setBranchFilter] = useState('ALL');
  const [localError, setLocalError] = useState(null);
  const [busy, setBusy] = useState(false);

  // Per-offering loaded cohorts & instructors
  const [cohortsByOffering, setCohortsByOffering] = useState({});
  const [instructorsByOffering, setInstructorsByOffering] = useState({});
  const [expandedOfferingId, setExpandedOfferingId] = useState(null);

  // Sessions Drawer
  const [sessionsCohort, setSessionsCohort] = useState(null);
  const [sessionsList, setSessionsList] = useState([]);

  // Roster Drawer
  const [rosterCohort, setRosterCohort] = useState(null);
  const [rosterItems, setRosterItems] = useState([]);

  // Create Offering modal
  const [offeringOpen, setOfferingOpen] = useState(false);
  const [oBranchId, setOBranchId] = useState('');
  const [oCourseId, setOCourseId] = useState('');
  const [oVersionId, setOVersionId] = useState('');
  const [oTitle, setOTitle] = useState('');
  const [oMode, setOMode] = useState(3);
  const [oPrice, setOPrice] = useState('0');
  const [oCurrency, setOCurrency] = useState('USD');
  const [oCapacity, setOCapacity] = useState('30');

  // Assign Instructor modal
  const [assignTarget, setAssignTarget] = useState(null);
  const [instructorId, setInstructorId] = useState('');
  const [instructorRole, setInstructorRole] = useState('Lead Instructor');

  // Create Cohort modal
  const [cohortTarget, setCohortTarget] = useState(null);
  const [cohortName, setCohortName] = useState('');
  const [cohortStart, setCohortStart] = useState('');
  const [cohortEnd, setCohortEnd] = useState('');
  const [cohortCap, setCohortCap] = useState('25');
  const [cohortTz, setCohortTz] = useState('UTC');

  // Schedule Session modal
  const [sessionCohortId, setSessionCohortId] = useState(null);
  const [sessionTitle, setSessionTitle] = useState('');
  const [sessionStart, setSessionStart] = useState('');
  const [sessionEnd, setSessionEnd] = useState('');
  const [sessionUrl, setSessionUrl] = useState('');
  const [sessionLoc, setSessionLoc] = useState('');

  // Branch Availability modal
  const [avModalOpen, setAvModalOpen] = useState(false);
  const [avBranchId, setAvBranchId] = useState('');
  const [avCourseId, setAvCourseId] = useState('');
  const [avNotes, setAvNotes] = useState('');
  const [avAutoApprove, setAvAutoApprove] = useState(true);

  useEffect(() => {
    if (!academyId) return;
    dispatch(fetchOfferingsThunk());
    if (courses.length === 0) dispatch(fetchCatalogThunk());
    if (peopleDirectory.length === 0) dispatch(fetchPeopleDirectoryThunk());
    if (accounts.length === 0) dispatch(fetchUsersAndMembershipsThunk());
  }, [academyId, dispatch]);

  const branchMap = useMemo(() => new Map(branches.map((b) => [b.id, b])), [branches]);
  const courseMap = useMemo(() => new Map(courses.map((c) => [c.id, c])), [courses]);
  const personMap = useMemo(() => new Map(peopleDirectory.map((d) => [d.person.id, d.person])), [peopleDirectory]);
  const accountMap = useMemo(() => new Map(accounts.map((a) => [a.id, a])), [accounts]);
  const publishedCourses = useMemo(
    () => courses.filter((c) => c.status === 1 && c.activePublishedVersionId),
    [courses]
  );

  const filteredOfferings = useMemo(() => {
    if (branchFilter === 'ALL') return offerings;
    return offerings.filter((o) => o.branchId === branchFilter);
  }, [offerings, branchFilter]);

  const loadOfferingDetails = async (offeringId) => {
    try {
      const [cRes, iRes] = await Promise.all([
        lmsApi.listOfferingCohorts(academyId, offeringId),
        lmsApi.listOfferingInstructors(academyId, offeringId),
      ]);
      setCohortsByOffering((prev) => ({ ...prev, [offeringId]: Array.isArray(cRes.data) ? cRes.data : [] }));
      setInstructorsByOffering((prev) => ({ ...prev, [offeringId]: Array.isArray(iRes.data) ? iRes.data : [] }));
    } catch (err) {
      setLocalError(extractApiError(err));
    }
  };

  const toggleExpandOffering = async (offeringId) => {
    if (expandedOfferingId === offeringId) {
      setExpandedOfferingId(null);
      return;
    }
    setExpandedOfferingId(offeringId);
    await loadOfferingDetails(offeringId);
  };

  const openSessionsDrawer = async (cohort) => {
    setSessionsCohort(cohort);
    setSessionsList([]);
    try {
      const res = await lmsApi.listCohortSessions(academyId, cohort.id);
      setSessionsList(Array.isArray(res.data) ? res.data : []);
    } catch (err) {
      setLocalError(extractApiError(err));
    }
  };

  const openRosterDrawer = async (cohort) => {
    setRosterCohort(cohort);
    setRosterItems([]);
    try {
      const res = await lmsApi.getCohortRoster(academyId, cohort.id);
      setRosterItems(Array.isArray(res.data) ? res.data : []);
    } catch (err) {
      setLocalError(extractApiError(err));
    }
  };

  const handleCourseSelect = (cid) => {
    setOCourseId(cid);
    const match = publishedCourses.find((c) => c.id === cid);
    setOVersionId(match?.activePublishedVersionId || '');
    if (match && !oTitle) setOTitle(match.title);
  };

  const handleCreateOffering = async (e) => {
    e.preventDefault();
    setBusy(true);
    setLocalError(null);
    try {
      await lmsApi.createOffering(academyId, {
        branchId: oBranchId,
        courseId: oCourseId,
        courseVersionId: oVersionId,
        title: oTitle.trim(),
        deliveryMode: Number(oMode),
        priceAmount: Number(oPrice) || 0,
        currency: oCurrency.trim() || 'USD',
        capacityLimit: oCapacity ? Number(oCapacity) : null,
      });
      setOfferingOpen(false);
      setOTitle('');
      dispatch(pushToast({ variant: 'success', title: 'Offering created', message: 'Publish it to make it visible to learners.' }));
      dispatch(fetchOfferingsThunk());
    } catch (err) {
      setLocalError(extractApiError(err));
    } finally {
      setBusy(false);
    }
  };

  const handlePublishOffering = async (offeringId) => {
    setBusy(true);
    setLocalError(null);
    try {
      await lmsApi.publishOffering(academyId, offeringId);
      dispatch(pushToast({ variant: 'success', title: 'Offering published', message: 'Now live on the public academy catalog.' }));
      dispatch(fetchOfferingsThunk());
    } catch (err) {
      setLocalError(extractApiError(err));
    } finally {
      setBusy(false);
    }
  };

  const handleAssignInstructor = async (e) => {
    e.preventDefault();
    if (!assignTarget || !instructorId) return;
    setBusy(true);
    setLocalError(null);
    try {
      await lmsApi.assignOfferingInstructor(academyId, assignTarget.id, {
        instructorPersonId: instructorId,
        roleLabel: instructorRole.trim() || null,
      });
      const targetId = assignTarget.id;
      setAssignTarget(null);
      dispatch(pushToast({ variant: 'success', title: 'Instructor assigned', message: `Added to '${assignTarget.title}'.` }));
      await loadOfferingDetails(targetId);
    } catch (err) {
      setLocalError(extractApiError(err));
    } finally {
      setBusy(false);
    }
  };

  const handleCreateCohort = async (e) => {
    e.preventDefault();
    if (!cohortTarget) return;
    setBusy(true);
    setLocalError(null);
    try {
      await lmsApi.createCohort(academyId, cohortTarget.id, {
        name: cohortName.trim(),
        startsAtUtc: new Date(cohortStart).toISOString(),
        endsAtUtc: cohortEnd ? new Date(cohortEnd).toISOString() : null,
        capacityLimit: cohortCap ? Number(cohortCap) : null,
        timeZone: cohortTz.trim() || 'UTC',
      });
      const targetId = cohortTarget.id;
      setCohortTarget(null);
      setCohortName('');
      dispatch(pushToast({ variant: 'success', title: 'Cohort created', message: 'Publish this cohort to open learner enrollment.' }));
      setExpandedOfferingId(targetId);
      await loadOfferingDetails(targetId);
    } catch (err) {
      setLocalError(extractApiError(err));
    } finally {
      setBusy(false);
    }
  };

  const handlePublishCohort = async (offeringId, cohortId) => {
    setBusy(true);
    setLocalError(null);
    try {
      await lmsApi.publishCohort(academyId, cohortId);
      dispatch(pushToast({ variant: 'success', title: 'Cohort published', message: 'Open for learner enrollments.' }));
      await loadOfferingDetails(offeringId);
    } catch (err) {
      setLocalError(extractApiError(err));
    } finally {
      setBusy(false);
    }
  };

  const handleScheduleSession = async (e) => {
    e.preventDefault();
    if (!sessionCohortId) return;
    setBusy(true);
    setLocalError(null);
    try {
      await lmsApi.scheduleCohortSession(academyId, sessionCohortId, {
        title: sessionTitle.trim(),
        startsAtUtc: new Date(sessionStart).toISOString(),
        endsAtUtc: new Date(sessionEnd).toISOString(),
        meetingUrl: sessionUrl.trim() || null,
        locationLabel: sessionLoc.trim() || null,
      });
      const cid = sessionCohortId;
      setSessionCohortId(null);
      setSessionTitle('');
      setSessionUrl('');
      setSessionLoc('');
      dispatch(pushToast({ variant: 'success', title: 'Session scheduled', message: 'Added to the cohort live schedule.' }));
      if (sessionsCohort?.id === cid) {
        await openSessionsDrawer(sessionsCohort);
      }
    } catch (err) {
      setLocalError(extractApiError(err));
    } finally {
      setBusy(false);
    }
  };

  const handleRequestAvailability = async (e) => {
    e.preventDefault();
    setBusy(true);
    setLocalError(null);
    try {
      await lmsApi.requestBranchAvailability(academyId, {
        branchId: avBranchId,
        courseId: avCourseId,
        notes: avNotes.trim() || null,
        autoApprove: avAutoApprove,
      });
      setAvModalOpen(false);
      setAvNotes('');
      dispatch(pushToast({ variant: 'success', title: avAutoApprove ? 'Branch authorized' : 'Availability requested', message: 'Branch availability updated.' }));
      dispatch(fetchOfferingsThunk());
    } catch (err) {
      setLocalError(extractApiError(err));
    } finally {
      setBusy(false);
    }
  };

  const handleApproveAvailability = async (availabilityId) => {
    setBusy(true);
    setLocalError(null);
    try {
      await lmsApi.approveBranchAvailability(academyId, availabilityId, 'Approved in Offerings Console');
      dispatch(pushToast({ variant: 'success', title: 'Availability approved', message: 'Branch may now run offerings for this course.' }));
      dispatch(fetchOfferingsThunk());
    } catch (err) {
      setLocalError(extractApiError(err));
    } finally {
      setBusy(false);
    }
  };

  return (
    <div>
      <div className="d-flex flex-wrap align-items-center justify-content-between gap-3 mb-4">
        <div>
          <h4 className="fw-bold mb-1">Offerings, Cohorts &amp; Branch Approvals</h4>
          <p className="text-muted small mb-0">
            Deliver published courses across branches, assign faculty, manage cohorts, schedule sessions, and view rosters.
          </p>
        </div>
        <div className="d-flex flex-wrap align-items-center gap-2">
          <div className="coh-segmented">
            <button type="button" className={tab === 'offerings' ? 'active' : ''} onClick={() => setTab('offerings')}>
              Offerings ({offerings.length})
            </button>
            <button type="button" className={tab === 'availability' ? 'active' : ''} onClick={() => setTab('availability')}>
              Branch Approvals ({availabilities.length})
            </button>
          </div>
          {tab === 'offerings' ? (
            <button type="button" className="btn btn-primary btn-sm px-3" onClick={() => setOfferingOpen(true)}>
              <i className="bi bi-plus-lg me-1" /> New Offering
            </button>
          ) : (
            <button type="button" className="btn btn-primary btn-sm px-3" onClick={() => setAvModalOpen(true)}>
              <i className="bi bi-plus-lg me-1" /> Request Approval
            </button>
          )}
        </div>
      </div>

      {(error || localError) && <AlertBanner error={localError || error} onDismiss={() => setLocalError(null)} />}

      {tab === 'offerings' ? (
        <>
          {branches.length > 0 && (
            <div className="d-flex flex-wrap gap-1 mb-3">
              <button
                type="button"
                className={`btn btn-sm ${branchFilter === 'ALL' ? 'btn-dark' : 'btn-light border text-secondary'}`}
                onClick={() => setBranchFilter('ALL')}
              >
                All Branches
              </button>
              {branches.map((b) => (
                <button
                  key={b.id}
                  type="button"
                  className={`btn btn-sm ${branchFilter === b.id ? 'btn-primary' : 'btn-light border text-secondary'}`}
                  onClick={() => setBranchFilter(b.id)}
                >
                  {b.name}
                </button>
              ))}
            </div>
          )}

          {loading && offerings.length === 0 ? (
            <div className="coh-card"><SkeletonTable rows={5} cols={5} /></div>
          ) : filteredOfferings.length === 0 ? (
            <div className="coh-card">
              <EmptyState
                icon="bi-calendar3"
                tone="amber"
                title="No course offerings found"
                description="Authorize a branch for a published course, then create an offering and cohort schedule."
                actionLabel="Create Offering"
                onAction={() => setOfferingOpen(true)}
              />
            </div>
          ) : (
            <div className="d-flex flex-column gap-3 coh-stagger">
              {filteredOfferings.map((o) => {
                const isExpanded = expandedOfferingId === o.id;
                const branch = branchMap.get(o.branchId);
                const course = courseMap.get(o.courseId);
                const cohorts = cohortsByOffering[o.id] || [];
                const instructors = instructorsByOffering[o.id] || [];

                return (
                  <div key={o.id} className="coh-card overflow-hidden">
                    <div className="p-4">
                      <div className="d-flex flex-wrap align-items-start justify-content-between gap-3">
                        <div>
                          <div className="d-flex flex-wrap align-items-center gap-2 mb-1">
                            <h5 className="fw-bold mb-0">{o.title}</h5>
                            <span className={`coh-status-pill ${o.status === 1 ? 'coh-status-active' : o.status === 0 ? 'coh-status-pending' : 'coh-status-inactive'}`}>
                              <span className="coh-status-dot" />
                              {OFFERING_STATUS[o.status]}
                            </span>
                            <span className="coh-status-pill coh-status-sky">{OFFERING_DELIVERY_MODE[o.deliveryMode]}</span>
                          </div>
                          <div className="small text-muted d-flex flex-wrap align-items-center gap-2">
                            <span className="fw-semibold text-dark tabular-nums">{o.currency} {o.priceAmount}</span>
                            <span>·</span>
                            <span>{course?.title || 'Course'}</span>
                            <span>·</span>
                            <span><i className="bi bi-geo-alt me-1" />{branch?.name || o.branchId.slice(0, 8)}</span>
                            <span>·</span>
                            <span>Cap: {o.capacityLimit ?? 'Unlimited'}</span>
                          </div>
                        </div>

                        <div className="d-flex flex-wrap gap-2">
                          {o.status === 0 && (
                            <button type="button" className="btn btn-teal btn-sm" onClick={() => handlePublishOffering(o.id)} disabled={busy}>
                              Publish
                            </button>
                          )}
                          <button type="button" className="btn btn-light border btn-sm" onClick={() => setAssignTarget(o)}>
                            <i className="bi bi-person-plus me-1" /> Instructor
                          </button>
                          <button type="button" className="btn btn-outline-primary btn-sm" onClick={() => setCohortTarget(o)}>
                            <i className="bi bi-calendar-plus me-1" /> Cohort
                          </button>
                          <button type="button" className="btn btn-light border btn-sm" onClick={() => toggleExpandOffering(o.id)}>
                            {isExpanded ? 'Hide Details' : 'Cohorts & Faculty'} <i className={`bi bi-chevron-${isExpanded ? 'up' : 'down'} ms-1`} />
                          </button>
                        </div>
                      </div>
                    </div>

                    {isExpanded && (
                      <div className="border-top bg-light p-4 coh-page-enter">
                        {/* Instructors */}
                        <div className="mb-4">
                          <div className="small fw-bold text-uppercase text-muted mb-2">
                            Assigned Instructors ({instructors.length})
                          </div>
                          {instructors.length === 0 ? (
                            <div className="small text-muted">No instructors assigned yet.</div>
                          ) : (
                            <div className="d-flex flex-wrap gap-2">
                              {instructors.map((inst) => {
                                const p = personMap.get(inst.instructorPersonId);
                                return (
                                  <span key={inst.id} className="badge text-bg-white border text-dark py-2 px-3 d-inline-flex align-items-center gap-2">
                                    <i className="bi bi-person-badge text-primary" />
                                    <span>{p ? `${p.firstName} ${p.lastName}` : inst.instructorPersonId.slice(0, 8)}</span>
                                    <span className="text-muted fw-normal">({inst.roleLabel})</span>
                                  </span>
                                );
                              })}
                            </div>
                          )}
                        </div>

                        {/* Cohorts (Draft + Published) */}
                        <div className="small fw-bold text-uppercase text-muted mb-2">
                          Cohorts ({cohorts.length})
                        </div>
                        {cohorts.length === 0 ? (
                          <div className="small text-muted">No cohorts scheduled yet.</div>
                        ) : (
                          <div className="table-responsive bg-white border rounded-3">
                            <table className="table coh-table mb-0">
                              <thead>
                                <tr>
                                  <th>Cohort</th>
                                  <th>Start (UTC)</th>
                                  <th>Capacity</th>
                                  <th>Status</th>
                                  <th className="text-end">Actions</th>
                                </tr>
                              </thead>
                              <tbody>
                                {cohorts.map((c) => (
                                  <tr key={c.id}>
                                    <td className="fw-semibold">{c.name}</td>
                                    <td className="small text-muted tabular-nums">{formatUtc(c.startsAtUtc)}</td>
                                    <td className="small tabular-nums">{c.capacityLimit ?? '∞'}</td>
                                    <td>
                                      <span className={`coh-status-pill ${c.status === 1 ? 'coh-status-active' : 'coh-status-pending'}`}>
                                        <span className="coh-status-dot" />
                                        {OFFERING_STATUS[c.status]}
                                      </span>
                                    </td>
                                    <td className="text-end">
                                      <div className="d-inline-flex gap-1">
                                        {c.status === 0 && (
                                          <button type="button" className="btn btn-teal btn-sm py-0 px-2" onClick={() => handlePublishCohort(o.id, c.id)}>
                                            Publish
                                          </button>
                                        )}
                                        <button type="button" className="btn btn-light border btn-sm py-0 px-2" onClick={() => openSessionsDrawer(c)}>
                                          Sessions
                                        </button>
                                        <button type="button" className="btn btn-light border btn-sm py-0 px-2" onClick={() => openRosterDrawer(c)}>
                                          Roster
                                        </button>
                                      </div>
                                    </td>
                                  </tr>
                                ))}
                              </tbody>
                            </table>
                          </div>
                        )}
                      </div>
                    )}
                  </div>
                );
              })}
            </div>
          )}
        </>
      ) : (
        <div className="coh-card">
          {availabilities.length === 0 ? (
            <EmptyState
              icon="bi-check2-square"
              tone="teal"
              title="No branch course approvals yet"
              description="Authorize a branch to offer a course before creating offerings."
              actionLabel="Request Approval"
              onAction={() => setAvModalOpen(true)}
            />
          ) : (
            <div className="table-responsive">
              <table className="table coh-table mb-0">
                <thead>
                  <tr>
                    <th>Branch</th>
                    <th>Course</th>
                    <th>Status</th>
                    <th>Notes</th>
                    <th className="text-end">Action</th>
                  </tr>
                </thead>
                <tbody>
                  {availabilities.map((a) => {
                    const br = branchMap.get(a.branchId);
                    const co = courseMap.get(a.courseId);
                    return (
                      <tr key={a.id}>
                        <td className="fw-semibold">{br ? `${br.name} (${br.code || '—'})` : <CopyIdChip value={a.branchId} />}</td>
                        <td>{co?.title || <CopyIdChip value={a.courseId} />}</td>
                        <td>
                          <span className={`coh-status-pill ${a.status === 1 ? 'coh-status-active' : a.status === 0 ? 'coh-status-pending' : 'coh-status-suspended'}`}>
                            <span className="coh-status-dot" />
                            {BRANCH_AVAILABILITY_STATUS[a.status]}
                          </span>
                        </td>
                        <td className="small text-muted">{a.notes || '—'}</td>
                        <td className="text-end">
                          {a.status === 0 && (
                            <button type="button" className="btn btn-teal btn-sm" onClick={() => handleApproveAvailability(a.id)}>
                              Approve
                            </button>
                          )}
                        </td>
                      </tr>
                    );
                  })}
                </tbody>
              </table>
            </div>
          )}
        </div>
      )}

      {/* Create Offering Modal */}
      <AppModal open={offeringOpen} title="Create Course Offering" onClose={() => setOfferingOpen(false)}>
        <form onSubmit={handleCreateOffering}>
          <div className="mb-3">
            <label className="form-label small fw-semibold">Published Course</label>
            <select className="form-select form-select-sm" value={oCourseId} onChange={(e) => handleCourseSelect(e.target.value)} required>
              <option value="">Select published course...</option>
              {publishedCourses.map((c) => <option key={c.id} value={c.id}>{c.title}</option>)}
            </select>
          </div>
          <div className="mb-3">
            <label className="form-label small fw-semibold">Offering Title</label>
            <input className="form-control form-control-sm" value={oTitle} onChange={(e) => setOTitle(e.target.value)} required />
          </div>
          <div className="mb-3">
            <label className="form-label small fw-semibold">Branch</label>
            <select className="form-select form-select-sm" value={oBranchId} onChange={(e) => setOBranchId(e.target.value)} required>
              <option value="">Select branch...</option>
              {branches.map((b) => <option key={b.id} value={b.id}>{b.name} {b.code ? `(${b.code})` : ''}</option>)}
            </select>
          </div>
          <div className="row g-2 mb-4">
            <div className="col-6">
              <label className="form-label small fw-semibold">Delivery Mode</label>
              <select className="form-select form-select-sm" value={oMode} onChange={(e) => setOMode(Number(e.target.value))}>
                {Object.entries(OFFERING_DELIVERY_MODE).map(([k, v]) => <option key={k} value={k}>{v}</option>)}
              </select>
            </div>
            <div className="col-3">
              <label className="form-label small fw-semibold">Price</label>
              <input type="number" step="0.01" className="form-control form-control-sm" value={oPrice} onChange={(e) => setOPrice(e.target.value)} />
            </div>
            <div className="col-3">
              <label className="form-label small fw-semibold">Capacity</label>
              <input type="number" min="1" className="form-control form-control-sm" value={oCapacity} onChange={(e) => setOCapacity(e.target.value)} />
            </div>
          </div>
          <div className="d-flex justify-content-end gap-2">
            <button type="button" className="btn btn-light border btn-sm" onClick={() => setOfferingOpen(false)}>Cancel</button>
            <button type="submit" className="btn btn-primary btn-sm px-3" disabled={busy || !oVersionId || !oBranchId}>Create Offering</button>
          </div>
        </form>
      </AppModal>

      {/* Request Branch Availability Modal */}
      <AppModal open={avModalOpen} title="Request Branch Course Approval" onClose={() => setAvModalOpen(false)}>
        <form onSubmit={handleRequestAvailability}>
          <div className="mb-3">
            <label className="form-label small fw-semibold">Branch</label>
            <select className="form-select form-select-sm" value={avBranchId} onChange={(e) => setAvBranchId(e.target.value)} required>
              <option value="">Select branch...</option>
              {branches.map((b) => <option key={b.id} value={b.id}>{b.name} {b.code ? `(${b.code})` : ''}</option>)}
            </select>
          </div>
          <div className="mb-3">
            <label className="form-label small fw-semibold">Course</label>
            <select className="form-select form-select-sm" value={avCourseId} onChange={(e) => setAvCourseId(e.target.value)} required>
              <option value="">Select course...</option>
              {courses.map((c) => <option key={c.id} value={c.id}>{c.title}</option>)}
            </select>
          </div>
          <div className="mb-3">
            <label className="form-label small fw-semibold">Notes (optional)</label>
            <input className="form-control form-control-sm" value={avNotes} onChange={(e) => setAvNotes(e.target.value)} />
          </div>
          <div className="form-check form-switch mb-4">
            <input id="avAuto" type="checkbox" className="form-check-input" checked={avAutoApprove} onChange={(e) => setAvAutoApprove(e.target.checked)} />
            <label htmlFor="avAuto" className="form-check-label small">Auto-approve immediately</label>
          </div>
          <div className="d-flex justify-content-end gap-2">
            <button type="button" className="btn btn-light border btn-sm" onClick={() => setAvModalOpen(false)}>Cancel</button>
            <button type="submit" className="btn btn-primary btn-sm px-3" disabled={busy}>Submit</button>
          </div>
        </form>
      </AppModal>

      {/* Assign Instructor Modal */}
      <AppModal open={Boolean(assignTarget)} title={`Assign Instructor — ${assignTarget?.title || ''}`} onClose={() => setAssignTarget(null)} size="sm">
        <form onSubmit={handleAssignInstructor}>
          <div className="mb-3">
            <label className="form-label small fw-semibold">Person</label>
            <select className="form-select form-select-sm" value={instructorId} onChange={(e) => setInstructorId(e.target.value)} required>
              <option value="">Select person...</option>
              {peopleDirectory.map((d) => (
                <option key={d.person.id} value={d.person.id}>
                  {d.person.firstName} {d.person.lastName} {d.hasInstructorProfile ? '(Instructor)' : ''}
                </option>
              ))}
            </select>
          </div>
          <div className="mb-4">
            <label className="form-label small fw-semibold">Role Label</label>
            <input className="form-control form-control-sm" value={instructorRole} onChange={(e) => setInstructorRole(e.target.value)} />
          </div>
          <div className="d-flex justify-content-end gap-2">
            <button type="button" className="btn btn-light border btn-sm" onClick={() => setAssignTarget(null)}>Cancel</button>
            <button type="submit" className="btn btn-primary btn-sm" disabled={busy}>Assign</button>
          </div>
        </form>
      </AppModal>

      {/* Create Cohort Modal */}
      <AppModal open={Boolean(cohortTarget)} title={`Create Cohort — ${cohortTarget?.title || ''}`} onClose={() => setCohortTarget(null)}>
        <form onSubmit={handleCreateCohort}>
          <div className="mb-3">
            <label className="form-label small fw-semibold">Cohort Name</label>
            <input className="form-control form-control-sm" value={cohortName} onChange={(e) => setCohortName(e.target.value)} required />
          </div>
          <div className="row g-2 mb-3">
            <div className="col-6">
              <label className="form-label small fw-semibold">Starts At</label>
              <input type="datetime-local" className="form-control form-control-sm" value={cohortStart} onChange={(e) => setCohortStart(e.target.value)} required />
            </div>
            <div className="col-6">
              <label className="form-label small fw-semibold">Ends At (optional)</label>
              <input type="datetime-local" className="form-control form-control-sm" value={cohortEnd} onChange={(e) => setCohortEnd(e.target.value)} />
            </div>
          </div>
          <div className="row g-2 mb-4">
            <div className="col-6">
              <label className="form-label small fw-semibold">Capacity</label>
              <input type="number" min="1" className="form-control form-control-sm" value={cohortCap} onChange={(e) => setCohortCap(e.target.value)} />
            </div>
            <div className="col-6">
              <label className="form-label small fw-semibold">Time Zone</label>
              <input className="form-control form-control-sm font-mono" value={cohortTz} onChange={(e) => setCohortTz(e.target.value)} />
            </div>
          </div>
          <div className="d-flex justify-content-end gap-2">
            <button type="button" className="btn btn-light border btn-sm" onClick={() => setCohortTarget(null)}>Cancel</button>
            <button type="submit" className="btn btn-primary btn-sm px-3" disabled={busy}>Create Cohort</button>
          </div>
        </form>
      </AppModal>

      {/* Sessions Drawer */}
      <DetailDrawer
        open={Boolean(sessionsCohort)}
        title={`Scheduled Sessions — ${sessionsCohort?.name || ''}`}
        subtitle={`${sessionsList.length} session(s)`}
        onClose={() => setSessionsCohort(null)}
      >
        <div className="d-flex flex-column gap-3">
          <button
            type="button"
            className="btn btn-primary btn-sm align-self-start"
            onClick={() => setSessionCohortId(sessionsCohort.id)}
          >
            <i className="bi bi-plus-lg me-1" /> Schedule New Session
          </button>

          {sessionsList.length === 0 ? (
            <EmptyState icon="bi-calendar-event" tone="amber" title="No sessions scheduled" description="Schedule live online or in-person sessions for this cohort." />
          ) : (
            sessionsList.map((s) => (
              <div key={s.id} className="coh-card p-3">
                <div className="fw-semibold small mb-1">{s.title}</div>
                <div className="small text-muted tabular-nums mb-2">
                  {formatUtc(s.startsAtUtc)} — {formatUtc(s.endsAtUtc)}
                </div>
                <div className="d-flex flex-wrap align-items-center justify-content-between gap-2">
                  <span className="small text-muted">{s.locationLabel || 'Online'}</span>
                  {s.meetingUrl && (
                    <a href={s.meetingUrl} target="_blank" rel="noreferrer" className="btn btn-teal btn-sm py-0 px-2">
                      Join Link
                    </a>
                  )}
                </div>
              </div>
            ))
          )}
        </div>
      </DetailDrawer>

      {/* Schedule Session Modal */}
      <AppModal open={Boolean(sessionCohortId)} title="Schedule Live / In-Person Session" onClose={() => setSessionCohortId(null)}>
        <form onSubmit={handleScheduleSession}>
          <div className="mb-3">
            <label className="form-label small fw-semibold">Session Title</label>
            <input className="form-control form-control-sm" value={sessionTitle} onChange={(e) => setSessionTitle(e.target.value)} required />
          </div>
          <div className="row g-2 mb-3">
            <div className="col-6">
              <label className="form-label small fw-semibold">Starts At</label>
              <input type="datetime-local" className="form-control form-control-sm" value={sessionStart} onChange={(e) => setSessionStart(e.target.value)} required />
            </div>
            <div className="col-6">
              <label className="form-label small fw-semibold">Ends At</label>
              <input type="datetime-local" className="form-control form-control-sm" value={sessionEnd} onChange={(e) => setSessionEnd(e.target.value)} required />
            </div>
          </div>
          <div className="mb-3">
            <label className="form-label small fw-semibold">Meeting URL (optional)</label>
            <input type="url" className="form-control form-control-sm" value={sessionUrl} onChange={(e) => setSessionUrl(e.target.value)} placeholder="https://..." />
          </div>
          <div className="mb-4">
            <label className="form-label small fw-semibold">Location Label (optional)</label>
            <input className="form-control form-control-sm" value={sessionLoc} onChange={(e) => setSessionLoc(e.target.value)} />
          </div>
          <div className="d-flex justify-content-end gap-2">
            <button type="button" className="btn btn-light border btn-sm" onClick={() => setSessionCohortId(null)}>Cancel</button>
            <button type="submit" className="btn btn-primary btn-sm px-3" disabled={busy}>Schedule</button>
          </div>
        </form>
      </AppModal>

      {/* Roster Drawer */}
      <DetailDrawer
        open={Boolean(rosterCohort)}
        title={`Cohort Roster — ${rosterCohort?.name || ''}`}
        subtitle={`${rosterItems.length} enrolled learner(s)`}
        onClose={() => setRosterCohort(null)}
      >
        {rosterItems.length === 0 ? (
          <EmptyState icon="bi-people" tone="teal" title="No learners enrolled yet" description="Enrolled learners and their completion percentages appear here." />
        ) : (
          <div className="d-flex flex-column gap-2">
            {rosterItems.map((r) => {
              const p = r.personId ? personMap.get(r.personId) : null;
              const acc = accountMap.get(r.academyAccountId);
              const label = p ? `${p.firstName} ${p.lastName}` : acc?.email || acc?.loginIdentifier || r.academyAccountId.slice(0, 8);
              return (
                <div key={r.id} className="coh-card p-3">
                  <div className="d-flex align-items-center justify-content-between mb-2">
                    <div>
                      <div className="fw-semibold small">{label}</div>
                      {acc?.email && p && <div className="small text-muted">{acc.email}</div>}
                    </div>
                    <span className={`coh-status-pill ${r.status === 1 ? 'coh-status-active' : r.status === 0 ? 'coh-status-sky' : 'coh-status-inactive'}`}>
                      {ENROLLMENT_STATUS[r.status]}
                    </span>
                  </div>
                  <div className="d-flex justify-content-between small text-muted mb-1">
                    <span>Progress</span>
                    <span className="fw-semibold text-dark tabular-nums">{Math.round(r.progressPercentage)}%</span>
                  </div>
                  <div className="coh-progress">
                    <div className="coh-progress-bar teal" style={{ width: `${r.progressPercentage}%` }} />
                  </div>
                </div>
              );
            })}
          </div>
        )}
      </DetailDrawer>
    </div>
  );
}
