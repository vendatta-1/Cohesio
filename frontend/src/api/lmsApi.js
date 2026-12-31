import axiosClient from './axiosClient';

export const lmsApi = {
  // ---------------- PUBLIC DISCOVERY & STOREFRONT ----------------
  resolveAcademyByHostname(hostname) {
    return axiosClient.get('/api/v1/public/academies/resolve', {
      params: { hostname },
      skipAuth: true,
    });
  },

  getPublicAcademyProfile(academyId) {
    return axiosClient.get(`/api/v1/public/academies/${academyId}`, { skipAuth: true });
  },

  listPublicCourses(academyId) {
    return axiosClient.get(`/api/v1/public/academies/${academyId}/courses`, { skipAuth: true });
  },

  getPublicCourseDetail(academyId, slug) {
    return axiosClient.get(`/api/v1/public/academies/${academyId}/courses/${slug}`, { skipAuth: true });
  },

  listPublicOfferings(academyId) {
    return axiosClient.get(`/api/v1/public/academies/${academyId}/offerings`, { skipAuth: true });
  },

  // ---------------- PEOPLE & PROFILES ----------------
  getMyProfile(academyId) {
    return axiosClient.get(`/api/v1/academy/people/academies/${academyId}/me`);
  },

  upsertMyProfile(academyId, payload) {
    return axiosClient.put(`/api/v1/academy/people/academies/${academyId}/me`, {
      ...payload,
      academyId,
    });
  },

  listPersons(academyId) {
    return axiosClient.get(`/api/v1/academy/people/academies/${academyId}/persons`);
  },

  listPeopleDirectory(academyId) {
    return axiosClient.get(`/api/v1/academy/people/academies/${academyId}/persons/directory`);
  },

  getPersonDetail(academyId, personId) {
    return axiosClient.get(`/api/v1/academy/people/academies/${academyId}/persons/${personId}`);
  },

  createPerson(academyId, payload) {
    return axiosClient.post(
      `/api/v1/academy/people/academies/${academyId}/persons`,
      { ...payload, academyId },
      { idempotent: true }
    );
  },

  upsertStudentProfile(academyId, personId, payload) {
    return axiosClient.put(
      `/api/v1/academy/people/academies/${academyId}/persons/${personId}/student-profile`,
      { ...payload, academyId, personId }
    );
  },

  upsertInstructorProfile(academyId, personId, payload) {
    return axiosClient.put(
      `/api/v1/academy/people/academies/${academyId}/persons/${personId}/instructor-profile`,
      { ...payload, academyId, personId }
    );
  },

  linkPersonToAccount(academyId, personId, academyAccountId) {
    return axiosClient.post(
      `/api/v1/academy/people/academies/${academyId}/persons/${personId}/link-account`,
      { academyId, personId, academyAccountId }
    );
  },

  // ---------------- CATALOG & CURRICULUM ----------------
  listCategories(academyId) {
    return axiosClient.get(`/api/v1/academy/catalog/academies/${academyId}/categories`);
  },

  createCategory(academyId, payload) {
    return axiosClient.post(`/api/v1/academy/catalog/academies/${academyId}/categories`, {
      ...payload,
      academyId,
    });
  },

  listCourses(academyId) {
    return axiosClient.get(`/api/v1/academy/catalog/academies/${academyId}/courses`);
  },

  createCourse(academyId, payload) {
    return axiosClient.post(
      `/api/v1/academy/catalog/academies/${academyId}/courses`,
      { ...payload, academyId },
      { idempotent: true }
    );
  },

  getCourseById(academyId, courseId) {
    return axiosClient.get(`/api/v1/academy/catalog/academies/${academyId}/courses/${courseId}`);
  },

  createDraftVersion(academyId, courseId, changeSummary) {
    return axiosClient.post(
      `/api/v1/academy/catalog/academies/${academyId}/courses/${courseId}/versions`,
      { academyId, courseId, changeSummary: changeSummary || null }
    );
  },

  getVersionCurriculum(academyId, courseId, versionId) {
    return axiosClient.get(
      `/api/v1/academy/catalog/academies/${academyId}/courses/${courseId}/versions/${versionId}/curriculum`
    );
  },

  updateDraftCurriculum(academyId, courseId, versionId, { learningOutcomes, sections }) {
    return axiosClient.put(
      `/api/v1/academy/catalog/academies/${academyId}/courses/${courseId}/versions/${versionId}/curriculum`,
      { academyId, courseId, versionId, learningOutcomes, sections }
    );
  },

  publishCourseVersion(academyId, courseId, versionId) {
    return axiosClient.post(
      `/api/v1/academy/catalog/academies/${academyId}/courses/${courseId}/versions/${versionId}/publish`
    );
  },

  archiveCourse(academyId, courseId) {
    return axiosClient.post(`/api/v1/academy/catalog/academies/${academyId}/courses/${courseId}/archive`);
  },

  // ---------------- OFFERINGS, COHORTS & SESSIONS ----------------
  listOfferings(academyId, branchId = null) {
    return axiosClient.get(`/api/v1/academy/offerings/academies/${academyId}/offerings`, {
      params: branchId ? { branchId } : undefined,
    });
  },

  listAcademyBranches(academyId) {
    return axiosClient.get(`/api/v1/academy/tenancy/academies/${academyId}/branches`);
  },

  listBranchAvailabilities(academyId) {
    return axiosClient.get(`/api/v1/academy/offerings/academies/${academyId}/branch-availabilities`);
  },

  listOfferingCohorts(academyId, offeringId) {
    return axiosClient.get(
      `/api/v1/academy/offerings/academies/${academyId}/offerings/${offeringId}/cohorts`
    );
  },

  listOfferingInstructors(academyId, offeringId) {
    return axiosClient.get(
      `/api/v1/academy/offerings/academies/${academyId}/offerings/${offeringId}/instructors`
    );
  },

  listCohortSessions(academyId, cohortId) {
    return axiosClient.get(
      `/api/v1/academy/offerings/academies/${academyId}/cohorts/${cohortId}/sessions`
    );
  },

  requestBranchAvailability(academyId, payload) {
    return axiosClient.post(
      `/api/v1/academy/offerings/academies/${academyId}/branch-availabilities`,
      { ...payload, academyId }
    );
  },

  approveBranchAvailability(academyId, availabilityId, notes) {
    return axiosClient.post(
      `/api/v1/academy/offerings/academies/${academyId}/branch-availabilities/${availabilityId}/approve`,
      { academyId, availabilityId, notes: notes || null }
    );
  },

  createOffering(academyId, payload) {
    return axiosClient.post(
      `/api/v1/academy/offerings/academies/${academyId}/offerings`,
      { ...payload, academyId },
      { idempotent: true }
    );
  },

  publishOffering(academyId, offeringId) {
    return axiosClient.post(
      `/api/v1/academy/offerings/academies/${academyId}/offerings/${offeringId}/publish`
    );
  },

  assignOfferingInstructor(academyId, offeringId, { instructorPersonId, roleLabel }) {
    return axiosClient.post(
      `/api/v1/academy/offerings/academies/${academyId}/offerings/${offeringId}/instructors`,
      { academyId, offeringId, instructorPersonId, roleLabel: roleLabel || null }
    );
  },

  createCohort(academyId, offeringId, payload) {
    return axiosClient.post(
      `/api/v1/academy/offerings/academies/${academyId}/offerings/${offeringId}/cohorts`,
      { ...payload, academyId, offeringId },
      { idempotent: true }
    );
  },

  publishCohort(academyId, cohortId) {
    return axiosClient.post(
      `/api/v1/academy/offerings/academies/${academyId}/cohorts/${cohortId}/publish`
    );
  },

  scheduleCohortSession(academyId, cohortId, payload) {
    return axiosClient.post(
      `/api/v1/academy/offerings/academies/${academyId}/cohorts/${cohortId}/sessions`,
      { ...payload, academyId, cohortId }
    );
  },

  // ---------------- LEARNING & CLASSROOM ----------------
  enrollInCohort(academyId, { cohortId, personId = null }) {
    return axiosClient.post(
      `/api/v1/academy/learning/academies/${academyId}/enrollments`,
      { academyId, cohortId, personId },
      { idempotent: true }
    );
  },

  listMyEnrollments(academyId) {
    return axiosClient.get(`/api/v1/academy/learning/academies/${academyId}/my-enrollments`);
  },

  getEnrollmentProgress(academyId, enrollmentId) {
    return axiosClient.get(
      `/api/v1/academy/learning/academies/${academyId}/enrollments/${enrollmentId}/progress`
    );
  },

  updateLessonProgress(academyId, enrollmentId, lessonId, { status, lastPositionSeconds = null }) {
    return axiosClient.put(
      `/api/v1/academy/learning/academies/${academyId}/enrollments/${enrollmentId}/lessons/${lessonId}/progress`,
      { academyId, enrollmentId, lessonId, status: Number(status), lastPositionSeconds }
    );
  },

  withdrawEnrollment(academyId, enrollmentId) {
    return axiosClient.post(
      `/api/v1/academy/learning/academies/${academyId}/enrollments/${enrollmentId}/withdraw`
    );
  },

  getCohortRoster(academyId, cohortId) {
    return axiosClient.get(
      `/api/v1/academy/learning/academies/${academyId}/cohorts/${cohortId}/roster`
    );
  },
};
