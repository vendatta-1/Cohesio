import { createAsyncThunk, createSlice } from '@reduxjs/toolkit';
import { lmsApi } from '../../api/lmsApi';
import { extractApiError } from '../../api/axiosClient';

export const fetchAcademyOverviewMetricsThunk = createAsyncThunk(
  'lms/fetchOverviewMetrics',
  async (_, { getState }) => {
    const { academyId } = getState().auth;
    if (!academyId) return null;

    const [coursesRes, offeringsRes, personsRes, enrollmentsRes, myProfileRes, branchesRes] =
      await Promise.allSettled([
        lmsApi.listCourses(academyId),
        lmsApi.listOfferings(academyId),
        lmsApi.listPersons(academyId),
        lmsApi.listMyEnrollments(academyId),
        lmsApi.getMyProfile(academyId),
        lmsApi.listAcademyBranches(academyId),
      ]);

    return {
      courses: coursesRes.status === 'fulfilled' && Array.isArray(coursesRes.value.data) ? coursesRes.value.data : [],
      offerings: offeringsRes.status === 'fulfilled' && Array.isArray(offeringsRes.value.data) ? offeringsRes.value.data : [],
      persons: personsRes.status === 'fulfilled' && Array.isArray(personsRes.value.data) ? personsRes.value.data : [],
      myEnrollments: enrollmentsRes.status === 'fulfilled' && Array.isArray(enrollmentsRes.value.data) ? enrollmentsRes.value.data : [],
      myProfile: myProfileRes.status === 'fulfilled' ? myProfileRes.value.data : null,
      branches: branchesRes.status === 'fulfilled' && Array.isArray(branchesRes.value.data) ? branchesRes.value.data : [],
    };
  }
);

export const fetchMyProfileThunk = createAsyncThunk(
  'lms/fetchMyProfile',
  async (_, { getState, rejectWithValue }) => {
    try {
      const { academyId } = getState().auth;
      const res = await lmsApi.getMyProfile(academyId);
      return res.data;
    } catch (error) {
      return rejectWithValue(extractApiError(error));
    }
  }
);

export const fetchCatalogThunk = createAsyncThunk(
  'lms/fetchCatalog',
  async (_, { getState, rejectWithValue }) => {
    try {
      const { academyId } = getState().auth;
      const [categoriesRes, coursesRes] = await Promise.all([
        lmsApi.listCategories(academyId),
        lmsApi.listCourses(academyId),
      ]);
      return {
        categories: Array.isArray(categoriesRes.data) ? categoriesRes.data : [],
        courses: Array.isArray(coursesRes.data) ? coursesRes.data : [],
      };
    } catch (error) {
      return rejectWithValue(extractApiError(error));
    }
  }
);

export const fetchPeopleDirectoryThunk = createAsyncThunk(
  'lms/fetchPeopleDirectory',
  async (_, { getState, rejectWithValue }) => {
    try {
      const { academyId } = getState().auth;
      const res = await lmsApi.listPeopleDirectory(academyId);
      return Array.isArray(res.data) ? res.data : [];
    } catch (error) {
      return rejectWithValue(extractApiError(error));
    }
  }
);

export const fetchPersonsThunk = createAsyncThunk(
  'lms/fetchPersons',
  async (_, { getState, rejectWithValue }) => {
    try {
      const { academyId } = getState().auth;
      const res = await lmsApi.listPersons(academyId);
      return Array.isArray(res.data) ? res.data : [];
    } catch (error) {
      return rejectWithValue(extractApiError(error));
    }
  }
);

export const fetchOfferingsThunk = createAsyncThunk(
  'lms/fetchOfferings',
  async (_, { getState, rejectWithValue }) => {
    try {
      const { academyId } = getState().auth;
      const [staffRes, publicRes, branchesRes, availRes] = await Promise.allSettled([
        lmsApi.listOfferings(academyId),
        lmsApi.listPublicOfferings(academyId),
        lmsApi.listAcademyBranches(academyId),
        lmsApi.listBranchAvailabilities(academyId),
      ]);
      return {
        offerings: staffRes.status === 'fulfilled' && Array.isArray(staffRes.value.data) ? staffRes.value.data : [],
        publicOfferings: publicRes.status === 'fulfilled' && Array.isArray(publicRes.value.data) ? publicRes.value.data : [],
        branches: branchesRes.status === 'fulfilled' && Array.isArray(branchesRes.value.data) ? branchesRes.value.data : [],
        availabilities: availRes.status === 'fulfilled' && Array.isArray(availRes.value.data) ? availRes.value.data : [],
      };
    } catch (error) {
      return rejectWithValue(extractApiError(error));
    }
  }
);

export const fetchMyEnrollmentsThunk = createAsyncThunk(
  'lms/fetchMyEnrollments',
  async (_, { getState, rejectWithValue }) => {
    try {
      const { academyId } = getState().auth;
      const [enrollmentsRes, publicOfferingsRes, publicCoursesRes] = await Promise.allSettled([
        lmsApi.listMyEnrollments(academyId),
        lmsApi.listPublicOfferings(academyId),
        lmsApi.listPublicCourses(academyId),
      ]);
      return {
        myEnrollments: enrollmentsRes.status === 'fulfilled' && Array.isArray(enrollmentsRes.value.data) ? enrollmentsRes.value.data : [],
        publicOfferings: publicOfferingsRes.status === 'fulfilled' && Array.isArray(publicOfferingsRes.value.data) ? publicOfferingsRes.value.data : [],
        publicCourses: publicCoursesRes.status === 'fulfilled' && Array.isArray(publicCoursesRes.value.data) ? publicCoursesRes.value.data : [],
      };
    } catch (error) {
      return rejectWithValue(extractApiError(error));
    }
  }
);

const initialState = {
  persons: [],
  peopleDirectory: [],
  myProfile: null,
  branches: [],
  availabilities: [],
  categories: [],
  courses: [],
  publicCourses: [],
  offerings: [],
  publicOfferings: [],
  myEnrollments: [],
  loading: false,
  error: null,
};

const lmsSlice = createSlice({
  name: 'lms',
  initialState,
  reducers: {
    resetLmsState() {
      return initialState;
    },
  },
  extraReducers: (builder) => {
    builder
      .addCase(fetchAcademyOverviewMetricsThunk.fulfilled, (state, action) => {
        if (!action.payload) return;
        state.courses = action.payload.courses;
        state.offerings = action.payload.offerings;
        state.persons = action.payload.persons;
        state.myEnrollments = action.payload.myEnrollments;
        state.branches = action.payload.branches;
        if (action.payload.myProfile) state.myProfile = action.payload.myProfile;
      })
      .addCase(fetchMyProfileThunk.fulfilled, (state, action) => {
        state.myProfile = action.payload;
      })
      .addCase(fetchCatalogThunk.pending, (state) => {
        state.loading = true;
        state.error = null;
      })
      .addCase(fetchCatalogThunk.fulfilled, (state, action) => {
        state.loading = false;
        state.categories = action.payload.categories;
        state.courses = action.payload.courses;
      })
      .addCase(fetchCatalogThunk.rejected, (state, action) => {
        state.loading = false;
        state.error = action.payload;
      })
      .addCase(fetchPeopleDirectoryThunk.pending, (state) => {
        state.loading = true;
        state.error = null;
      })
      .addCase(fetchPeopleDirectoryThunk.fulfilled, (state, action) => {
        state.loading = false;
        state.peopleDirectory = action.payload;
        state.persons = action.payload.map((d) => d.person);
      })
      .addCase(fetchPeopleDirectoryThunk.rejected, (state, action) => {
        state.loading = false;
        state.error = action.payload;
      })
      .addCase(fetchPersonsThunk.fulfilled, (state, action) => {
        state.persons = action.payload;
      })
      .addCase(fetchOfferingsThunk.pending, (state) => {
        state.loading = true;
        state.error = null;
      })
      .addCase(fetchOfferingsThunk.fulfilled, (state, action) => {
        state.loading = false;
        state.offerings = action.payload.offerings;
        state.publicOfferings = action.payload.publicOfferings;
        state.branches = action.payload.branches;
        state.availabilities = action.payload.availabilities;
      })
      .addCase(fetchOfferingsThunk.rejected, (state, action) => {
        state.loading = false;
        state.error = action.payload;
      })
      .addCase(fetchMyEnrollmentsThunk.pending, (state) => {
        state.loading = true;
        state.error = null;
      })
      .addCase(fetchMyEnrollmentsThunk.fulfilled, (state, action) => {
        state.loading = false;
        state.myEnrollments = action.payload.myEnrollments;
        state.publicOfferings = action.payload.publicOfferings;
        state.publicCourses = action.payload.publicCourses;
      })
      .addCase(fetchMyEnrollmentsThunk.rejected, (state, action) => {
        state.loading = false;
        state.error = action.payload;
      });
  },
});

export const { resetLmsState } = lmsSlice.actions;
export default lmsSlice.reducer;
