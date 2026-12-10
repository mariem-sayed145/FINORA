import { useCallback, useEffect, useRef, useState } from 'react';
import api from './api.js';
import { getStoredUser } from './lib/auth.js';
import {
  getRealtimeState,
  retryRealtime,
  subscribeRealtimeStatus,
} from './lib/realtime.js';

/**
 * Bilingual labels hook — persists chosen language in localStorage and updates
 * document dir/lang attributes.
 */
export function useLabels() {
  const [lang, setLang] = useState(
    () => localStorage.getItem('finora-lang') ?? 'en',
  );

  useEffect(() => {
    localStorage.setItem('finora-lang', lang);
    document.documentElement.dir = lang === 'ar' ? 'rtl' : 'ltr';
    document.documentElement.lang = lang;
  }, [lang]);

  const get = useCallback(
    (en, ar) => (lang === 'ar' ? ar : en),
    [lang],
  );

  return { lang, setLang, get };
}

function getInitialTheme() {
  try {
    const saved = localStorage.getItem('finora-theme');
    if (saved === 'light' || saved === 'dark') return saved;
    if (window.matchMedia && window.matchMedia('(prefers-color-scheme: dark)').matches) {
      return 'dark';
    }
  } catch {
    // Ignore storage/media failures
  }
  return 'light';
}

function applyTheme(theme) {
  document.documentElement.setAttribute('data-theme', theme);
  document.documentElement.style.colorScheme = theme;
  const meta = document.querySelector('meta[name="theme-color"]');
  if (meta) {
    meta.setAttribute('content', theme === 'dark' ? '#0B1426' : '#F4F7FB');
  }
}

/**
 * Light / Dark theme hook synced across all components and persisted in localStorage.
 */
export function useTheme() {
  const [theme, setThemeState] = useState(getInitialTheme);

  const setTheme = useCallback((next) => {
    const resolved = next === 'light' ? 'light' : 'dark';
    try {
      localStorage.setItem('finora-theme', resolved);
    } catch {
      // Ignore storage failures
    }
    applyTheme(resolved);
    setThemeState(resolved);
    window.dispatchEvent(new CustomEvent('finora:theme-changed', { detail: resolved }));
  }, []);

  const toggleTheme = useCallback(() => {
    setTheme(theme === 'light' ? 'dark' : 'light');
  }, [theme, setTheme]);

  useEffect(() => {
    applyTheme(theme);
    const onThemeEvent = (e) => {
      if (e.detail === 'light' || e.detail === 'dark') {
        setThemeState(e.detail);
      }
    };
    const onStorage = (e) => {
      if (e.key === 'finora-theme' && (e.newValue === 'light' || e.newValue === 'dark')) {
        applyTheme(e.newValue);
        setThemeState(e.newValue);
      }
    };
    window.addEventListener('finora:theme-changed', onThemeEvent);
    window.addEventListener('storage', onStorage);
    return () => {
      window.removeEventListener('finora:theme-changed', onThemeEvent);
      window.removeEventListener('storage', onStorage);
    };
  }, [theme]);

  return { theme, setTheme, toggleTheme };
}

/**
 * Reactive current authenticated user cached from /auth/login or /auth/me.
 */
export function useCurrentUser() {
  const [user, setUser] = useState(() => getStoredUser());

  useEffect(() => {
    const sync = () => setUser(getStoredUser());
    window.addEventListener('finora:user-updated', sync);
    window.addEventListener('storage', sync);
    return () => {
      window.removeEventListener('finora:user-updated', sync);
      window.removeEventListener('storage', sync);
    };
  }, []);

  return user;
}

/**
 * Real-time SignalR notification hub connection state and retry helper.
 */
export function useRealtimeStatus() {
  const [state, setState] = useState(() => getRealtimeState());

  useEffect(() => {
    return subscribeRealtimeStatus(setState);
  }, []);

  return { ...state, reconnect: retryRealtime };
}

/**
 * Unread notification count, synced via SignalR events, local actions, and fallback polling.
 */
export function useUnreadCount() {
  const [count, setCount] = useState(0);

  useEffect(() => {
    let active = true;

    const loadCount = () => {
      const user = getStoredUser();
      if (!localStorage.getItem('finora_token') || user?.mustChangePassword) {
        if (active) setCount(0);
        return;
      }
      api
        .get('/notifications/unread-count')
        .then((data) => {
          const value = Number(data?.unreadCount ?? 0) || 0;
          if (active) setCount(value);
        })
        .catch(() => {
          // Keep last known count on transient failure
        });
    };

    loadCount();
    window.addEventListener('notifications:changed', loadCount);
    window.addEventListener('finora:user-updated', loadCount);
    const timer = setInterval(loadCount, 60000);

    return () => {
      active = false;
      window.removeEventListener('notifications:changed', loadCount);
      window.removeEventListener('finora:user-updated', loadCount);
      clearInterval(timer);
    };
  }, []);

  return { count };
}

/**
 * Data-fetching hook with loading/error state and manual reload.
 */
export function useAsync(fn, deps = []) {
  const fnRef = useRef(fn);
  useEffect(() => {
    fnRef.current = fn;
  });
  const [tick, setTick] = useState(0);
  const [state, setState] = useState({
    data: null,
    loading: true,
    error: null,
  });

  const reload = useCallback(() => {
    setTick((n) => n + 1);
  }, []);

  useEffect(() => {
    let cancelled = false;
    const timer = window.setTimeout(() => {
      if (cancelled) return;
      setState((prev) => ({ ...prev, loading: true, error: null }));
      Promise.resolve()
        .then(() => fnRef.current())
        .then((data) => {
          if (!cancelled) setState({ data, loading: false, error: null });
        })
        .catch((error) => {
          if (!cancelled) setState({ data: null, loading: false, error: error.message });
        });
    }, 120);
    return () => {
      cancelled = true;
      window.clearTimeout(timer);
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [tick, ...deps]);

  return { ...state, reload };
}

/**
 * Write-operation hook: POST/PUT/DELETE with loading and error state.
 */
export function useMutation(fn) {
  const fnRef = useRef(fn);
  useEffect(() => {
    fnRef.current = fn;
  });
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState(null);
  const mounted = useRef(true);

  useEffect(() => {
    mounted.current = true;
    return () => {
      mounted.current = false;
    };
  }, []);

  const mutate = useCallback(async (...args) => {
    setLoading(true);
    setError(null);
    try {
      const data = await fnRef.current(...args);
      if (mounted.current) setLoading(false);
      return data;
    } catch (err) {
      if (mounted.current) {
        setError(err?.message ?? 'Request failed');
        setLoading(false);
      }
      throw err;
    }
  }, []);

  const reset = useCallback(() => {
    setError(null);
    setLoading(false);
  }, []);

  return { mutate, loading, error, reset };
}
