import axios from 'axios';
import { API_BASE_URL } from '../constants/iamConstants';

// Keep access token strictly in JS memory (never localStorage) to prevent XSS theft.
let authBridge = {
  getAccessToken: () => null,
  getContext: () => 'platform',
  getAcademyId: () => '',
  getRefreshToken: () => '',
  useCookieTransport: () => true,
  onTokensRefreshed: () => {},
  onAuthExpired: () => {},
};

export function configureAuthBridge(bridge) {
  authBridge = { ...authBridge, ...bridge };
}

export function createIdempotencyKey() {
  if (typeof crypto !== 'undefined' && typeof crypto.randomUUID === 'function') {
    return crypto.randomUUID();
  }
  return `idem-${Date.now()}-${Math.random().toString(16).slice(2)}`;
}

export function extractApiError(error) {
  const response = error?.response;
  const data = response?.data;
  const correlationId = response?.headers?.['x-correlation-id'] || null;

  if (data && typeof data === 'object') {
    const validationErrors = data.errors
      ? Object.entries(data.errors)
          .map(([field, messages]) => `${field}: ${Array.isArray(messages) ? messages.join(', ') : messages}`)
          .join(' | ')
      : null;

    return {
      status: response?.status || data.status || 500,
      code: data.code || data.errorCode || `HTTP_${response?.status || 500}`,
      title: data.title || 'Request failed',
      detail: validationErrors || data.detail || data.message || error.message || 'Unexpected error.',
      correlationId,
    };
  }

  return {
    status: response?.status || 0,
    code: 'NETWORK_ERROR',
    title: 'Cannot reach Cohesio API',
    detail: error?.message || `Verify backend is running at ${API_BASE_URL}.`,
    correlationId,
  };
}

const axiosClient = axios.create({
  baseURL: API_BASE_URL,
  withCredentials: true,
  headers: {
    'Content-Type': 'application/json',
  },
});

axiosClient.interceptors.request.use((config) => {
  const token = authBridge.getAccessToken();
  if (token && !config.skipAuth) {
    config.headers.Authorization = `Bearer ${token}`;
  }
  if (config.idempotent && !config.headers['Idempotency-Key']) {
    config.headers['Idempotency-Key'] = createIdempotencyKey();
  }
  return config;
});

let refreshPromise = null;

async function performSilentRefresh() {
  const context = authBridge.getContext();
  const useCookie = authBridge.useCookieTransport();
  const refreshToken = authBridge.getRefreshToken();
  const headers = useCookie ? { 'X-Auth-Transport': 'cookie' } : {};

  let url = '/api/platform/v1/auth/refresh';
  let payload = useCookie ? {} : { refreshToken };

  if (context === 'tenant') {
    url = '/api/v1/tenant-iam/auth/refresh';
  } else if (context === 'academy') {
    const academyId = authBridge.getAcademyId();
    url = `/api/v1/academy/iam/academies/${academyId}/auth/refresh`;
    payload = useCookie ? {} : { academyId, refreshToken };
  }

  const res = await axios.post(`${API_BASE_URL}${url}`, payload, {
    withCredentials: true,
    headers: { 'Content-Type': 'application/json', ...headers },
  });

  const tokens = res.data?.tokens;
  if (!tokens?.accessToken) {
    throw new Error('Refresh response did not contain a new access token.');
  }

  authBridge.onTokensRefreshed(tokens);
  return tokens.accessToken;
}

axiosClient.interceptors.response.use(
  (response) => response,
  async (error) => {
    const original = error?.config;
    const is401 = error?.response?.status === 401;

    if (is401 && original && !original._retry && !original.skipAuth) {
      original._retry = true;
      try {
        if (!refreshPromise) {
          refreshPromise = performSilentRefresh().finally(() => {
            refreshPromise = null;
          });
        }
        const newAccessToken = await refreshPromise;
        original.headers.Authorization = `Bearer ${newAccessToken}`;
        return axiosClient(original);
      } catch (refreshError) {
        authBridge.onAuthExpired();
        return Promise.reject(refreshError);
      }
    }

    return Promise.reject(error);
  }
);

export default axiosClient;
