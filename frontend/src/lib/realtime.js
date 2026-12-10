import { HubConnectionBuilder, HubConnectionState, LogLevel } from '@microsoft/signalr';
import api, { isTokenExpiringSoon, refreshSession } from '../api.js';
import { getStoredUser } from './auth.js';

function resolveHubUrl() {
  if (import.meta.env.VITE_HUB_URL) return import.meta.env.VITE_HUB_URL;
  const apiUrl = import.meta.env.VITE_API_URL;
  if (apiUrl && /^https?:\/\//i.test(apiUrl)) {
    try {
      const origin = new URL(apiUrl).origin;
      return `${origin}/hubs/notifications`;
    } catch {
      // Fall through to relative path
    }
  }
  return '/hubs/notifications';
}

let connection = null;
let status = 'disconnected'; // disconnected | connecting | connected | reconnecting | error
let lastError = null;
let startPromise = null;
const statusListeners = new Set();

function emitStatus(nextStatus, err = null) {
  status = nextStatus;
  lastError = err ? String(err.message ?? err) : null;
  for (const fn of statusListeners) {
    try {
      fn({ status, lastError });
    } catch {
      // Ignore subscriber errors
    }
  }
}

export function getRealtimeState() {
  return { status, lastError };
}

export function subscribeRealtimeStatus(listener) {
  statusListeners.add(listener);
  listener({ status, lastError });
  return () => statusListeners.delete(listener);
}

async function recoverMissedNotifications() {
  if (!localStorage.getItem('finora_token')) return;
  try {
    await api.get('/notifications/unread-count');
    window.dispatchEvent(new CustomEvent('notifications:changed'));
  } catch {
    // Non-fatal recovery failure
  }
}

async function getValidAccessToken() {
  let token = localStorage.getItem('finora_token');
  if (!token) return '';
  if (isTokenExpiringSoon(token, 45)) {
    try {
      const refreshed = await refreshSession();
      if (refreshed?.accessToken) token = refreshed.accessToken;
    } catch {
      // Return current token; backend or API interceptor will handle 401
    }
  }
  return token ?? '';
}

export async function startRealtime() {
  const token = localStorage.getItem('finora_token');
  const user = getStoredUser();
  if (!token || user?.mustChangePassword) {
    await stopRealtime();
    return;
  }

  if (connection && (connection.state === HubConnectionState.Connected || connection.state === HubConnectionState.Connecting || connection.state === HubConnectionState.Reconnecting)) {
    return;
  }
  if (startPromise) return startPromise;

  if (!connection) {
    connection = new HubConnectionBuilder()
      .withUrl(resolveHubUrl(), {
        accessTokenFactory: getValidAccessToken,
      })
      .withAutomaticReconnect([0, 2000, 5000, 10000, 30000])
      .configureLogging(LogLevel.Warning)
      .build();

    connection.on('NotificationReceived', (notification) => {
      window.dispatchEvent(new CustomEvent('notifications:received', { detail: notification }));
      window.dispatchEvent(new CustomEvent('notifications:changed'));
    });

    connection.onreconnecting((err) => {
      emitStatus('reconnecting', err ?? 'Connection lost. Attempting to reconnect...');
    });

    connection.onreconnected(async () => {
      emitStatus('connected', null);
      await recoverMissedNotifications();
    });

    connection.onclose((err) => {
      if (!localStorage.getItem('finora_token')) {
        emitStatus('disconnected', null);
      } else {
        emitStatus(err ? 'error' : 'disconnected', err ?? null);
      }
    });
  }

  emitStatus('connecting', null);
  startPromise = connection
    .start()
    .then(async () => {
      emitStatus('connected', null);
      await recoverMissedNotifications();
    })
    .catch((err) => {
      emitStatus('error', err ?? 'Unable to connect to real-time notifications.');
    })
    .finally(() => {
      startPromise = null;
    });

  return startPromise;
}

export async function retryRealtime() {
  await stopRealtime();
  return startRealtime();
}

export async function stopRealtime() {
  startPromise = null;
  if (connection) {
    const current = connection;
    connection = null;
    try {
      await current.stop();
    } catch {
      // Ignore stop errors
    }
  }
  emitStatus('disconnected', null);
}
