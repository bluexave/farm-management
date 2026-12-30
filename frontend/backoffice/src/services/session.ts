import { useSyncExternalStore } from 'react';
import { AdminLoginResponse, authApi } from './api';

const listeners = new Set<() => void>();
const keys = ['sessionId', 'expiresAt', 'absoluteExpiresAt', 'username'] as const;

const notify = () => listeners.forEach(listener => listener());

const subscribe = (listener: () => void) => {
  listeners.add(listener);
  const onStorage = (event: StorageEvent) => {
    if (event.storageArea === localStorage && (event.key === null || keys.some(key => key === event.key))) {
      listener();
    }
  };
  window.addEventListener('storage', onStorage);
  return () => {
    listeners.delete(listener);
    window.removeEventListener('storage', onStorage);
  };
};

export const getSessionId = () => localStorage.getItem('sessionId');

const getSnapshot = () => JSON.stringify(keys.map(key => localStorage.getItem(key)));
const getServerSnapshot = () => '[null,null,null,null]';

export function useSession() {
  const snapshot = useSyncExternalStore(subscribe, getSnapshot, getServerSnapshot);
  const [sessionId, , absoluteExpiresAt, username]: (string | null)[] = JSON.parse(snapshot);
  return {
    sessionId,
    username,
    absoluteExpiresAt,
  };
}

export function saveSession(username: string, session: AdminLoginResponse) {
  localStorage.setItem('sessionId', session.sessionId);
  localStorage.setItem('expiresAt', session.expiresAt);
  localStorage.setItem('absoluteExpiresAt', session.absoluteExpiresAt);
  localStorage.setItem('username', username);
  notify();
}

export function clearSession(expectedSessionId?: string) {
  if (expectedSessionId !== undefined && getSessionId() !== expectedSessionId) return;
  keys.forEach(key => localStorage.removeItem(key));
  notify();
}

export async function logoutSession() {
  const sessionId = getSessionId();
  if (sessionId) await authApi.logout(sessionId);
  if (getSessionId() !== sessionId) return false;
  clearSession();
  return true;
}
