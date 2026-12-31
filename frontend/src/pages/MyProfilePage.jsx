import React, { useEffect, useState } from 'react';
import { useDispatch, useSelector } from 'react-redux';
import { fetchMyProfileThunk } from '../features/lms/lmsSlice';
import { pushToast } from '../features/ui/uiSlice';
import { lmsApi } from '../api/lmsApi';
import { extractApiError } from '../api/axiosClient';
import { getAcademyInitials } from '../utils/portalAccess';
import AlertBanner from '../components/common/AlertBanner';
import { PageLoadingFallback } from '../components/common/SkeletonLoader';

export default function MyProfilePage() {
  const dispatch = useDispatch();
  const { academyId, currentUser } = useSelector((s) => s.auth);
  const { myProfile, loading } = useSelector((s) => s.lms);

  const [firstName, setFirstName] = useState('');
  const [lastName, setLastName] = useState('');
  const [email, setEmail] = useState('');
  const [phone, setPhone] = useState('');
  const [avatarUrl, setAvatarUrl] = useState('');
  const [educationLevel, setEducationLevel] = useState('');
  const [bio, setBio] = useState('');
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState(null);

  useEffect(() => {
    if (academyId) {
      dispatch(fetchMyProfileThunk());
    }
  }, [academyId, dispatch]);

  useEffect(() => {
    if (myProfile?.person) {
      setFirstName(myProfile.person.firstName || '');
      setLastName(myProfile.person.lastName || '');
      setEmail(myProfile.person.email || currentUser?.email || '');
      setPhone(myProfile.person.phone || '');
      setAvatarUrl(myProfile.person.avatarUrl || '');
    } else if (currentUser) {
      const parts = (currentUser.displayName || '').trim().split(/\s+/);
      setFirstName((prev) => prev || parts[0] || '');
      setLastName((prev) => prev || parts.slice(1).join(' ') || '');
      setEmail((prev) => prev || currentUser.email || '');
    }
    if (myProfile) {
      setEducationLevel(myProfile.studentEducationLevel || '');
      setBio(myProfile.studentBio || '');
    }
  }, [myProfile, currentUser]);

  const handleSave = async (e) => {
    e.preventDefault();
    if (!academyId) return;
    setSaving(true);
    setError(null);
    try {
      await lmsApi.upsertMyProfile(academyId, {
        firstName: firstName.trim(),
        lastName: lastName.trim(),
        email: email.trim(),
        phone: phone.trim() || null,
        avatarUrl: avatarUrl.trim() || null,
        educationLevel: educationLevel.trim() || null,
        bio: bio.trim() || null,
      });
      await dispatch(fetchMyProfileThunk());
      dispatch(
        pushToast({
          variant: 'success',
          title: 'Profile saved',
          message: 'Your personal information has been updated.',
        })
      );
    } catch (err) {
      setError(extractApiError(err));
    } finally {
      setSaving(false);
    }
  };

  if (loading && !myProfile) {
    return <PageLoadingFallback />;
  }

  const fullName = `${firstName} ${lastName}`.trim() || currentUser?.displayName || currentUser?.email || 'Member';
  const initials = getAcademyInitials(fullName);

  return (
    <div className="d-flex flex-column gap-4" style={{ maxWidth: 820 }}>
      <div>
        <h4 className="fw-bold mb-1">My Profile</h4>
        <p className="text-muted small mb-0">
          Update your contact information, learning background, and profile picture.
        </p>
      </div>

      {error && <AlertBanner error={error} onDismiss={() => setError(null)} />}

      <div className="coh-card p-4">
        <div className="d-flex flex-wrap align-items-center gap-3 pb-4 mb-4 border-bottom">
          {avatarUrl.trim() ? (
            <img
              src={avatarUrl.trim()}
              alt={fullName}
              className="rounded-circle object-fit-cover border"
              style={{ width: 64, height: 64 }}
            />
          ) : (
            <span
              className="rounded-circle d-inline-flex align-items-center justify-content-center text-white fw-bold fs-4"
              style={{
                width: 64,
                height: 64,
                background: 'linear-gradient(135deg, #0f766e, #0284c7)',
              }}
            >
              {initials}
            </span>
          )}
          <div>
            <h5 className="fw-bold mb-1">{fullName}</h5>
            <div className="small text-muted mb-2">{email}</div>
            <div className="d-flex flex-wrap gap-2">
              {myProfile?.hasStudentProfile && (
                <span className="coh-status-pill coh-status-active">Student</span>
              )}
              {myProfile?.hasInstructorProfile && (
                <span className="coh-status-pill coh-status-pending">Instructor</span>
              )}
              {!myProfile?.hasStudentProfile && !myProfile?.hasInstructorProfile && (
                <span className="badge text-bg-light border">Academy Member</span>
              )}
            </div>
          </div>
        </div>

        <form onSubmit={handleSave}>
          <div className="row g-3">
            <div className="col-md-6">
              <label className="form-label small fw-semibold">First Name</label>
              <input
                type="text"
                className="form-control form-control-sm"
                value={firstName}
                onChange={(e) => setFirstName(e.target.value)}
                required
              />
            </div>
            <div className="col-md-6">
              <label className="form-label small fw-semibold">Last Name</label>
              <input
                type="text"
                className="form-control form-control-sm"
                value={lastName}
                onChange={(e) => setLastName(e.target.value)}
                required
              />
            </div>
            <div className="col-md-6">
              <label className="form-label small fw-semibold">Email Address</label>
              <input
                type="email"
                className="form-control form-control-sm"
                value={email}
                onChange={(e) => setEmail(e.target.value)}
                required
              />
            </div>
            <div className="col-md-6">
              <label className="form-label small fw-semibold">Phone Number</label>
              <input
                type="text"
                className="form-control form-control-sm"
                value={phone}
                onChange={(e) => setPhone(e.target.value)}
                placeholder="+20 ..."
              />
            </div>
            <div className="col-12">
              <label className="form-label small fw-semibold">Avatar Image URL (optional)</label>
              <input
                type="url"
                className="form-control form-control-sm"
                value={avatarUrl}
                onChange={(e) => setAvatarUrl(e.target.value)}
                placeholder="https://..."
              />
            </div>
            <div className="col-md-6">
              <label className="form-label small fw-semibold">Education Level</label>
              <input
                type="text"
                className="form-control form-control-sm"
                value={educationLevel}
                onChange={(e) => setEducationLevel(e.target.value)}
                placeholder="e.g. Undergraduate, Graduate, Professional"
              />
            </div>
            <div className="col-12">
              <label className="form-label small fw-semibold">Short Bio</label>
              <textarea
                rows="3"
                className="form-control form-control-sm"
                value={bio}
                onChange={(e) => setBio(e.target.value)}
                placeholder="Share a little about your background and learning goals..."
              />
            </div>
          </div>

          <div className="d-flex justify-content-end mt-4">
            <button type="submit" className="btn btn-teal btn-sm px-4" disabled={saving}>
              {saving ? 'Saving...' : 'Save Changes'}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
}
