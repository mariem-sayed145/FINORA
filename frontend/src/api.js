import axios from 'axios';

/**
 * Single axios instance for the FINORA API.
 * Uses the relative /api/v1 base so Vite's dev proxy forwards every request to
 * the ASP.NET backend on port 5290 (see vite.config.js). Set VITE_API_URL in
 * a .env.local file when the API moves elsewhere.
 */
const api = axios.create({
  baseURL: import.meta.env.VITE_API_URL ?? '/api/v1',
  timeout: 30000,
  headers: { 'Content-Type': 'application/json' },
});

// Coalesce identical concurrent GETs so shared screen data is requested once.
const pendingGetRequests = new Map();
const axiosGet = api.get.bind(api);
api.get = (url, config = {}) => {
  if (config.signal || config.cancelToken) return axiosGet(url, config);

  const token = localStorage.getItem('finora_token') ?? '';
  const requestUri = api.getUri({ ...config, url, method: 'get' });
  const key = `${token}|${requestUri}`;
  const existing = pendingGetRequests.get(key);
  if (existing) return existing;

  const request = axiosGet(url, config);
  pendingGetRequests.set(key, request);
  request.then(
    () => pendingGetRequests.delete(key),
    () => pendingGetRequests.delete(key),
  );
  return request;
};

let refreshPromise = null;

export function clearSession() {
  localStorage.removeItem('finora_token');
  localStorage.removeItem('finora_refresh_token');
  localStorage.removeItem('finora_user');
}

export function isTokenExpiringSoon(token, bufferSeconds = 60) {
  if (!token || typeof token !== 'string') return true;
  try {
    const parts = token.split('.');
    if (parts.length < 2) return false;
    const base64 = parts[1].replace(/-/g, '+').replace(/_/g, '/');
    const json = atob(base64.padEnd(Math.ceil(base64.length / 4) * 4, '='));
    const claims = JSON.parse(json);
    if (typeof claims.exp !== 'number') return false;
    const nowSec = Math.floor(Date.now() / 1000);
    return claims.exp - nowSec <= bufferSeconds;
  } catch {
    return false;
  }
}

export async function refreshSession() {
  const accessToken = localStorage.getItem('finora_token');
  const refreshToken = localStorage.getItem('finora_refresh_token');
  if (!accessToken || !refreshToken) return null;

  if (!refreshPromise) {
    refreshPromise = axios
      .post(
        `${api.defaults.baseURL}/auth/refresh`,
        { accessToken, refreshToken },
        { timeout: 15000, headers: { 'Content-Type': 'application/json' } },
      )
      .then((res) => res.data)
      .finally(() => {
        refreshPromise = null;
      });
  }

  const refreshed = await refreshPromise;
  if (refreshed?.accessToken && refreshed?.refreshToken) {
    localStorage.setItem('finora_token', refreshed.accessToken);
    localStorage.setItem('finora_refresh_token', refreshed.refreshToken);
    if (refreshed.user) {
      localStorage.setItem('finora_user', JSON.stringify(refreshed.user));
      window.dispatchEvent(new CustomEvent('finora:user-updated'));
    }
    return refreshed;
  }
  return null;
}

function extractErrorCode(error) {
  const payload = error.response?.data;
  if (!error.response) return 'NETWORK_ERROR';
  if (payload && typeof payload === 'object') {
    if (typeof payload.error === 'object' && payload.error?.code) return String(payload.error.code);
    if (typeof payload.code === 'string') return payload.code;
    if (typeof payload.error === 'string') return payload.error;
    if (Array.isArray(payload.details) && payload.details[0]?.code) return String(payload.details[0].code);
  }
  return null;
}

function extractErrorMessage(error) {
  if (!error.response) {
    return 'Network error: unable to reach the server. Check your connection and retry.';
  }
  const status = error.response.status;
  const payload = error.response.data;

  if (typeof payload === 'string' && payload.trim()) {
    return payload.trim();
  }
  if (payload?.errors && typeof payload.errors === 'object') {
    const entries = Array.isArray(payload.errors)
      ? payload.errors
      : Object.values(payload.errors).flat();
    if (entries.length > 0) return String(entries[0]);
  }
  if (payload?.error && typeof payload.error === 'object') {
    if (payload.error.message) return String(payload.error.message);
    if (payload.error.code) return String(payload.error.code);
  }
  if (payload?.message) return String(payload.message);
  if (Array.isArray(payload?.details) && payload.details[0]?.message) {
    return String(payload.details[0].message);
  }
  if (Array.isArray(payload?.details) && payload.details[0]?.code) {
    return String(payload.details[0].code);
  }
  if (typeof payload?.error === 'string') return payload.error;
  if (payload?.title) return String(payload.title);

  if (status === 403) return 'You do not have permission to perform this action.';
  if (status === 404) return 'The requested record or resource was not found.';
  if (status === 409) return 'This operation conflicts with the current state of the record.';
  if (status === 429) {
    const retryAfter = Number(error.response?.headers?.['retry-after']);
    return Number.isFinite(retryAfter) && retryAfter > 0
      ? `The server is busy. Please retry in ${Math.ceil(retryAfter)} seconds.`
      : 'The server is busy. Please try again shortly.';
  }
  if (status === 503) return 'Service temporarily unavailable. Please retry shortly.';

  return error.message ?? 'Request failed';
}

/* Attach the bearer token from localStorage on every request. */
api.interceptors.request.use((config) => {
  if (typeof FormData !== 'undefined' && config.data instanceof FormData) {
    config.headers.delete('Content-Type');
  }
  const token = localStorage.getItem('finora_token');
  if (token) config.headers.Authorization = `Bearer ${token}`;
  return config;
});

/* Surface business failures and HTTP errors uniformly, and refresh expired access tokens once. */
api.interceptors.response.use(
  (response) => response.data,
  async (error) => {
    const status = error.response?.status;
    const originalConfig = error.config;
    const url = String(originalConfig?.url ?? '');

    if (
      status === 401 &&
      originalConfig &&
      !originalConfig._retry &&
      !url.includes('/auth/login') &&
      !url.includes('/auth/refresh') &&
      !url.includes('/auth/logout')
    ) {
      const accessToken = localStorage.getItem('finora_token');
      const refreshToken = localStorage.getItem('finora_refresh_token');

      if (accessToken && refreshToken) {
        originalConfig._retry = true;
        try {
          const refreshed = await refreshSession();
          if (refreshed?.accessToken) {
            originalConfig.headers = originalConfig.headers ?? {};
            originalConfig.headers.Authorization = `Bearer ${refreshed.accessToken}`;
            return api(originalConfig);
          }
        } catch {
          // Refresh failed; fall through to session clear + unauthorized event.
        }
      }

      const hadToken = Boolean(localStorage.getItem('finora_token'));
      clearSession();
      if (hadToken) {
        window.dispatchEvent(new CustomEvent('finora-unauthorized'));
      }
    }

    const code = extractErrorCode(error);
    if (status === 403 && code === 'PASSWORD_CHANGE_REQUIRED') {
      try {
        const raw = localStorage.getItem('finora_user');
        if (raw) {
          const parsed = JSON.parse(raw);
          if (!parsed.mustChangePassword) {
            parsed.mustChangePassword = true;
            localStorage.setItem('finora_user', JSON.stringify(parsed));
            window.dispatchEvent(new CustomEvent('finora:user-updated'));
          }
        }
      } catch {
        // Ignore parse error
      }
      window.dispatchEvent(new CustomEvent('finora-password-change-required'));
    }

    const wrapped = new Error(extractErrorMessage(error));
    wrapped.status = status;
    wrapped.code = code;
    wrapped.payload = error.response?.data;
    return Promise.reject(wrapped);
  },
);

export default api;
