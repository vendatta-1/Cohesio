import React, { useEffect, useMemo, useState } from 'react';
import { useDispatch, useSelector } from 'react-redux';
import { fetchMyProfileThunk, fetchPeopleDirectoryThunk } from '../features/lms/lmsSlice';
import { fetchUsersAndMembershipsThunk } from '../features/users/usersSlice';
import { pushToast } from '../features/ui/uiSlice';
import { lmsApi } from '../api/lmsApi';
import { extractApiError } from '../api/axiosClient';
import { PERSON_STATUS } from '../constants/iamConstants';
import CopyIdChip from '../components/common/CopyIdChip';
import AlertBanner from '../components/common/AlertBanner';
import AppModal from '../components/common/AppModal';
import DetailDrawer from '../components/common/DetailDrawer';
import EmptyState from '../components/common/EmptyState';
import { SkeletonTable } from '../components/common/SkeletonLoader';

export default function PeoplePage() {
  const dispatch = useDispatch();
  const { academyId } = useSelector((s) => s.auth);
  const { peopleDirectory, myProfile, loading, error } = useSelector((s) => s.lms);
  const { items: accounts } = useSelector((s) => s.users);

  const [tab, setTab] = useState('all'); // all | students | instructors | me
  const [search, setSearch] = useState('');
  const [createOpen, setCreateOpen] = useState(false);
  const [selectedDetail, setSelectedDetail] = useState(null);
  const [lastCreatedId, setLastCreatedId] = useState(null);
  const [busy, setBusy] = useState(false);
  const [localError, setLocalError] = useState(null);

  // Create Person form
  const [firstName, setFirstName] = useState('');
  const [lastName, setLastName] = useState('');
  const [email, setEmail] = useState('');
  const [phone, setPhone] = useState('');
  const [avatarUrl, setAvatarUrl] = useState('');

  // Person Drawer editors (hydrated from GET /persons/{id})
  const [eduLevel, setEduLevel] = useState('');
  const [studentBio, setStudentBio] = useState('');
  const [headline, setHeadline] = useState('');
  const [biography, setBiography] = useState('');
  const [qualifications, setQualifications] = useState('');
  const [expertise, setExpertise] = useState('');
  const [linkAccountId, setLinkAccountId] = useState('');

  // My Profile Self-Service form
  const [meFirst, setMeFirst] = useState('');
  const [meLast, setMeLast] = useState('');
  const [meEmail, setMeEmail] = useState('');
  const [mePhone, setMePhone] = useState('');
  const [meAvatar, setMeAvatar] = useState('');
  const [meEdu, setMeEdu] = useState('');
  const [meBio, setMeBio] = useState('');

  useEffect(() => {
    if (!academyId) return;
    dispatch(fetchPeopleDirectoryThunk());
    dispatch(fetchMyProfileThunk());
    if (accounts.length === 0) dispatch(fetchUsersAndMembershipsThunk());
  }, [academyId, dispatch]);

  useEffect(() => {
    if (myProfile?.person) {
      setMeFirst(myProfile.person.firstName || '');
      setMeLast(myProfile.person.lastName || '');
      setMeEmail(myProfile.person.email || '');
      setMePhone(myProfile.person.phone || '');
      setMeAvatar(myProfile.person.avatarUrl || '');
    }
    if (myProfile) {
      setMeEdu(myProfile.studentEducationLevel || '');
      setMeBio(myProfile.studentBio || '');
    }
  }, [myProfile]);

  const counts = useMemo(() => {
    return {
      all: peopleDirectory.length,
      students: peopleDirectory.filter((d) => d.hasStudentProfile).length,
      instructors: peopleDirectory.filter((d) => d.hasInstructorProfile).length,
    };
  }, [peopleDirectory]);

  const filtered = useMemo(() => {
    const q = search.trim().toLowerCase();
    return peopleDirectory.filter((d) => {
      if (tab === 'students' && !d.hasStudentProfile) return false;
      if (tab === 'instructors' && !d.hasInstructorProfile) return false;
      if (!q) return true;
      const p = d.person;
      return `${p.firstName} ${p.lastName} ${p.email} ${p.phone || ''} ${d.instructorHeadline || ''} ${d.studentEducationLevel || ''}`
        .toLowerCase()
        .includes(q);
    });
  }, [peopleDirectory, tab, search]);

  const openPersonDrawer = async (entry) => {
    setSelectedDetail(entry);
    setLocalError(null);
    setEduLevel(entry.studentEducationLevel || '');
    setStudentBio(entry.studentBio || '');
    setHeadline(entry.instructorHeadline || '');
    setBiography(entry.instructorBiography || '');
    setQualifications(entry.instructorQualifications || '');
    setExpertise(entry.instructorAreasOfExpertise || '');
    setLinkAccountId(entry.linkedAcademyAccountId || '');
    try {
      const res = await lmsApi.getPersonDetail(academyId, entry.person.id);
      const d = res.data;
      setSelectedDetail(d);
      setEduLevel(d.studentEducationLevel || '');
      setStudentBio(d.studentBio || '');
      setHeadline(d.instructorHeadline || '');
      setBiography(d.instructorBiography || '');
      setQualifications(d.instructorQualifications || '');
      setExpertise(d.instructorAreasOfExpertise || '');
      setLinkAccountId(d.linkedAcademyAccountId || '');
    } catch (err) {
      setLocalError(extractApiError(err));
    }
  };

  const handleCreatePerson = async (e) => {
    e.preventDefault();
    setBusy(true);
    setLocalError(null);
    try {
      const res = await lmsApi.createPerson(academyId, {
        firstName: firstName.trim(),
        lastName: lastName.trim(),
        email: email.trim(),
        phone: phone.trim() || null,
        avatarUrl: avatarUrl.trim() || null,
      });
      setLastCreatedId(res.data);
      setCreateOpen(false);
      setFirstName('');
      setLastName('');
      setEmail('');
      setPhone('');
      setAvatarUrl('');
      dispatch(pushToast({ variant: 'success', title: 'Person created', message: 'Added to the Academy directory.' }));
      dispatch(fetchPeopleDirectoryThunk());
    } catch (err) {
      setLocalError(extractApiError(err));
    } finally {
      setBusy(false);
    }
  };

  const handleSaveStudentProfile = async (e) => {
    e.preventDefault();
    if (!selectedDetail) return;
    setBusy(true);
    setLocalError(null);
    try {
      await lmsApi.upsertStudentProfile(academyId, selectedDetail.person.id, {
        educationLevel: eduLevel.trim() || null,
        bio: studentBio.trim() || null,
      });
      dispatch(pushToast({ variant: 'success', title: 'Student profile saved', message: `${selectedDetail.person.firstName} ${selectedDetail.person.lastName}` }));
      await dispatch(fetchPeopleDirectoryThunk());
      await openPersonDrawer(selectedDetail);
    } catch (err) {
      setLocalError(extractApiError(err));
    } finally {
      setBusy(false);
    }
  };

  const handleSaveInstructorProfile = async (e) => {
    e.preventDefault();
    if (!selectedDetail) return;
    setBusy(true);
    setLocalError(null);
    try {
      await lmsApi.upsertInstructorProfile(academyId, selectedDetail.person.id, {
        headline: headline.trim() || null,
        biography: biography.trim() || null,
        qualifications: qualifications.trim() || null,
        areasOfExpertise: expertise.trim() || null,
      });
      dispatch(pushToast({ variant: 'success', title: 'Instructor profile saved', message: `${selectedDetail.person.firstName} ${selectedDetail.person.lastName}` }));
      await dispatch(fetchPeopleDirectoryThunk());
      await openPersonDrawer(selectedDetail);
    } catch (err) {
      setLocalError(extractApiError(err));
    } finally {
      setBusy(false);
    }
  };

  const handleLinkAccount = async (e) => {
    e.preventDefault();
    if (!selectedDetail || !linkAccountId) return;
    setBusy(true);
    setLocalError(null);
    try {
      await lmsApi.linkPersonToAccount(academyId, selectedDetail.person.id, linkAccountId);
      dispatch(pushToast({ variant: 'success', title: 'Account linked', message: 'Person record linked to Academy account.' }));
      await dispatch(fetchPeopleDirectoryThunk());
      await openPersonDrawer(selectedDetail);
    } catch (err) {
      setLocalError(extractApiError(err));
    } finally {
      setBusy(false);
    }
  };

  const handleSaveMyProfile = async (e) => {
    e.preventDefault();
    setBusy(true);
    setLocalError(null);
    try {
      await lmsApi.upsertMyProfile(academyId, {
        firstName: meFirst.trim(),
        lastName: meLast.trim(),
        email: meEmail.trim(),
        phone: mePhone.trim() || null,
        avatarUrl: meAvatar.trim() || null,
        educationLevel: meEdu.trim() || null,
        bio: meBio.trim() || null,
      });
      dispatch(pushToast({ variant: 'success', title: 'Profile updated', message: 'Your academic profile has been saved.' }));
      dispatch(fetchMyProfileThunk());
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
          <h4 className="fw-bold mb-1">People, Students &amp; Instructors</h4>
          <p className="text-muted small mb-0">
            Manage learners, faculty profiles, and linked IAM accounts across this academy.
          </p>
        </div>
        <div className="d-flex flex-wrap align-items-center gap-2">
          <div className="coh-segmented">
            <button type="button" className={tab === 'all' ? 'active' : ''} onClick={() => setTab('all')}>
              All ({counts.all})
            </button>
            <button type="button" className={tab === 'students' ? 'active' : ''} onClick={() => setTab('students')}>
              Students ({counts.students})
            </button>
            <button type="button" className={tab === 'instructors' ? 'active' : ''} onClick={() => setTab('instructors')}>
              Instructors ({counts.instructors})
            </button>
            <button type="button" className={tab === 'me' ? 'active' : ''} onClick={() => setTab('me')}>
              My Profile
            </button>
          </div>
          {tab !== 'me' && (
            <button type="button" className="btn btn-primary btn-sm px-3" onClick={() => setCreateOpen(true)}>
              <i className="bi bi-person-plus me-1" /> Add Person
            </button>
          )}
        </div>
      </div>

      {(error || localError) && <AlertBanner error={localError || error} onDismiss={() => setLocalError(null)} />}

      {tab !== 'me' ? (
        <div className="coh-card">
          <div className="coh-card-header flex-wrap">
            <span className="small fw-semibold">
              {tab === 'students' ? 'Students Directory' : tab === 'instructors' ? 'Instructors Directory' : 'All Academy People'}{' '}
              <span className="text-muted tabular-nums">({filtered.length})</span>
            </span>
            <div className="input-group input-group-sm" style={{ maxWidth: 280 }}>
              <span className="input-group-text bg-white border-end-0 text-muted"><i className="bi bi-search" /></span>
              <input
                type="search"
                className="form-control border-start-0"
                placeholder="Search name, email, headline..."
                value={search}
                onChange={(e) => setSearch(e.target.value)}
              />
            </div>
          </div>

          {loading && peopleDirectory.length === 0 ? (
            <SkeletonTable rows={5} cols={5} />
          ) : filtered.length === 0 ? (
            <EmptyState
              icon="bi-person-lines-fill"
              tone="sky"
              title="No matching records"
              description="Add a Person record or update a person's Student/Instructor profile."
              actionLabel="Add Person"
              onAction={() => setCreateOpen(true)}
            />
          ) : (
            <div className="table-responsive">
              <table className="table coh-table mb-0">
                <thead>
                  <tr>
                    <th>Person</th>
                    <th>Roles &amp; Profiles</th>
                    <th>Contact</th>
                    <th>Account Link</th>
                    <th className="text-end">Manage</th>
                  </tr>
                </thead>
                <tbody>
                  {filtered.map((entry) => {
                    const p = entry.person;
                    const initials = `${p.firstName?.[0] || ''}${p.lastName?.[0] || ''}`.toUpperCase() || 'P';
                    return (
                      <tr
                        key={p.id}
                        className={`coh-clickable ${p.id === lastCreatedId ? 'coh-arise' : ''}`}
                        onClick={() => openPersonDrawer(entry)}
                      >
                        <td>
                          <div className="d-flex align-items-center gap-2">
                            {p.avatarUrl ? (
                              <img src={p.avatarUrl} alt="" className="rounded-circle object-fit-cover" style={{ width: 34, height: 34 }} />
                            ) : (
                              <span className="coh-module-badge sky rounded-circle" style={{ width: 34, height: 34, fontSize: '0.8rem' }}>
                                {initials}
                              </span>
                            )}
                            <div>
                              <div className="fw-semibold">{p.firstName} {p.lastName}</div>
                              {entry.instructorHeadline && (
                                <div className="small text-muted">{entry.instructorHeadline}</div>
                              )}
                            </div>
                          </div>
                        </td>
                        <td>
                          <div className="d-flex flex-wrap gap-1">
                            {entry.hasStudentProfile && (
                              <span className="coh-status-pill coh-status-active">Student</span>
                            )}
                            {entry.hasInstructorProfile && (
                              <span className="coh-status-pill coh-status-violet">Instructor</span>
                            )}
                            {!entry.hasStudentProfile && !entry.hasInstructorProfile && (
                              <span className="coh-status-pill coh-status-inactive">{PERSON_STATUS[p.status]}</span>
                            )}
                          </div>
                        </td>
                        <td>
                          <div className="small">{p.email}</div>
                          {p.phone && <div className="small text-muted">{p.phone}</div>}
                        </td>
                        <td>
                          {entry.linkedAcademyAccountId ? (
                            <CopyIdChip value={entry.linkedAcademyAccountId} />
                          ) : (
                            <span className="small text-muted fst-italic">Unlinked</span>
                          )}
                        </td>
                        <td className="text-end">
                          <button
                            type="button"
                            className="btn btn-light border btn-sm"
                            onClick={(e) => {
                              e.stopPropagation();
                              openPersonDrawer(entry);
                            }}
                          >
                            Edit <i className="bi bi-chevron-right ms-1" />
                          </button>
                        </td>
                      </tr>
                    );
                  })}
                </tbody>
              </table>
            </div>
          )}
        </div>
      ) : (
        <div className="coh-card p-4" style={{ maxWidth: 680 }}>
          <h6 className="fw-bold mb-1">My Academy Profile</h6>
          <p className="small text-muted mb-4">
            Keep your personal contact details and learner bio up to date.
          </p>
          <form onSubmit={handleSaveMyProfile}>
            <div className="row g-3 mb-3">
              <div className="col-sm-6">
                <label className="form-label small fw-semibold">First Name</label>
                <input className="form-control form-control-sm" value={meFirst} onChange={(e) => setMeFirst(e.target.value)} required />
              </div>
              <div className="col-sm-6">
                <label className="form-label small fw-semibold">Last Name</label>
                <input className="form-control form-control-sm" value={meLast} onChange={(e) => setMeLast(e.target.value)} required />
              </div>
              <div className="col-sm-6">
                <label className="form-label small fw-semibold">Email</label>
                <input type="email" className="form-control form-control-sm" value={meEmail} onChange={(e) => setMeEmail(e.target.value)} required />
              </div>
              <div className="col-sm-6">
                <label className="form-label small fw-semibold">Phone (optional)</label>
                <input className="form-control form-control-sm" value={mePhone} onChange={(e) => setMePhone(e.target.value)} />
              </div>
              <div className="col-12">
                <label className="form-label small fw-semibold">Avatar URL (optional)</label>
                <input className="form-control form-control-sm" value={meAvatar} onChange={(e) => setMeAvatar(e.target.value)} placeholder="https://..." />
              </div>
              <div className="col-sm-6">
                <label className="form-label small fw-semibold">Education Level</label>
                <input className="form-control form-control-sm" value={meEdu} onChange={(e) => setMeEdu(e.target.value)} placeholder="e.g. Bachelor's, Master's..." />
              </div>
              <div className="col-12">
                <label className="form-label small fw-semibold">Bio</label>
                <textarea rows="3" className="form-control form-control-sm" value={meBio} onChange={(e) => setMeBio(e.target.value)} />
              </div>
            </div>
            <button type="submit" className="btn btn-primary btn-sm px-4" disabled={busy}>
              {busy ? 'Saving...' : 'Save My Profile'}
            </button>
          </form>
        </div>
      )}

      {/* Create Person Modal */}
      <AppModal open={createOpen} title="Add Person to Academy" onClose={() => setCreateOpen(false)}>
        <form onSubmit={handleCreatePerson}>
          <div className="row g-2 mb-3">
            <div className="col-6">
              <label className="form-label small fw-semibold">First Name</label>
              <input className="form-control form-control-sm" value={firstName} onChange={(e) => setFirstName(e.target.value)} required />
            </div>
            <div className="col-6">
              <label className="form-label small fw-semibold">Last Name</label>
              <input className="form-control form-control-sm" value={lastName} onChange={(e) => setLastName(e.target.value)} required />
            </div>
          </div>
          <div className="mb-3">
            <label className="form-label small fw-semibold">Email</label>
            <input type="email" className="form-control form-control-sm" value={email} onChange={(e) => setEmail(e.target.value)} required />
          </div>
          <div className="mb-3">
            <label className="form-label small fw-semibold">Phone (optional)</label>
            <input className="form-control form-control-sm" value={phone} onChange={(e) => setPhone(e.target.value)} />
          </div>
          <div className="mb-4">
            <label className="form-label small fw-semibold">Avatar URL (optional)</label>
            <input className="form-control form-control-sm" value={avatarUrl} onChange={(e) => setAvatarUrl(e.target.value)} placeholder="https://..." />
          </div>
          <div className="d-flex justify-content-end gap-2">
            <button type="button" className="btn btn-light border btn-sm" onClick={() => setCreateOpen(false)}>Cancel</button>
            <button type="submit" className="btn btn-primary btn-sm px-3" disabled={busy}>
              {busy ? 'Creating...' : 'Create Person'}
            </button>
          </div>
        </form>
      </AppModal>

      {/* Person Detail Drawer */}
      <DetailDrawer
        open={Boolean(selectedDetail)}
        title={selectedDetail ? `${selectedDetail.person.firstName} ${selectedDetail.person.lastName}` : ''}
        subtitle={selectedDetail?.person.email}
        onClose={() => setSelectedDetail(null)}
      >
        {selectedDetail && (
          <div className="d-flex flex-column gap-4">
            <div className="d-flex flex-wrap align-items-center gap-2 small">
              <span className="text-muted">Person ID:</span>
              <CopyIdChip value={selectedDetail.person.id} full />
            </div>

            {/* Account Link */}
            <form onSubmit={handleLinkAccount} className="coh-card p-3">
              <h6 className="small fw-bold text-uppercase text-muted mb-2">Linked Academy Account</h6>
              {selectedDetail.linkedAcademyAccountId ? (
                <div className="small text-success d-flex align-items-center gap-2">
                  <i className="bi bi-link-45deg fs-5" />
                  <span>Linked to</span>
                  <CopyIdChip value={selectedDetail.linkedAcademyAccountId} full />
                </div>
              ) : (
                <div className="input-group input-group-sm">
                  <select className="form-select" value={linkAccountId} onChange={(e) => setLinkAccountId(e.target.value)} required>
                    <option value="">Select an IAM account...</option>
                    {accounts.map((a) => (
                      <option key={a.id} value={a.id}>
                        {a.email || a.loginIdentifier || a.id}
                      </option>
                    ))}
                  </select>
                  <button type="submit" className="btn btn-outline-primary" disabled={busy || !linkAccountId}>
                    Link
                  </button>
                </div>
              )}
            </form>

            {/* Student Profile */}
            <form onSubmit={handleSaveStudentProfile} className="coh-card p-3">
              <h6 className="small fw-bold text-uppercase text-muted mb-2">Student Profile</h6>
              <div className="mb-2">
                <label className="form-label small">Education Level</label>
                <input className="form-control form-control-sm" value={eduLevel} onChange={(e) => setEduLevel(e.target.value)} placeholder="e.g. Undergraduate" />
              </div>
              <div className="mb-3">
                <label className="form-label small">Bio</label>
                <textarea rows="2" className="form-control form-control-sm" value={studentBio} onChange={(e) => setStudentBio(e.target.value)} />
              </div>
              <button type="submit" className="btn btn-teal btn-sm" disabled={busy}>
                {selectedDetail.hasStudentProfile ? 'Update Student Profile' : 'Create Student Profile'}
              </button>
            </form>

            {/* Instructor Profile */}
            <form onSubmit={handleSaveInstructorProfile} className="coh-card p-3">
              <h6 className="small fw-bold text-uppercase text-muted mb-2">Instructor Profile</h6>
              <div className="mb-2">
                <label className="form-label small">Headline</label>
                <input className="form-control form-control-sm" value={headline} onChange={(e) => setHeadline(e.target.value)} placeholder="e.g. Principal Cloud Architect" />
              </div>
              <div className="mb-2">
                <label className="form-label small">Qualifications</label>
                <input className="form-control form-control-sm" value={qualifications} onChange={(e) => setQualifications(e.target.value)} placeholder="Degrees, certifications..." />
              </div>
              <div className="mb-2">
                <label className="form-label small">Areas of Expertise</label>
                <input className="form-control form-control-sm" value={expertise} onChange={(e) => setExpertise(e.target.value)} placeholder="e.g. .NET, React, Distributed Systems" />
              </div>
              <div className="mb-3">
                <label className="form-label small">Biography</label>
                <textarea rows="3" className="form-control form-control-sm" value={biography} onChange={(e) => setBiography(e.target.value)} />
              </div>
              <button type="submit" className="btn btn-violet btn-sm" disabled={busy}>
                {selectedDetail.hasInstructorProfile ? 'Update Instructor Profile' : 'Create Instructor Profile'}
              </button>
            </form>
          </div>
        )}
      </DetailDrawer>
    </div>
  );
}
