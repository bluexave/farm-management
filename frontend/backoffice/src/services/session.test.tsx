import { act, renderHook } from '@testing-library/react';
import { authApi } from './api';
import { logoutSession, saveSession, useSession } from './session';

const session = {
  sessionId: 'first',
  expiresAt: 'idle expiry',
  absoluteExpiresAt: 'maximum expiry',
};

afterEach(() => {
  jest.restoreAllMocks();
  localStorage.clear();
});

test('notifies subscribers when session details change and when another tab clears them', () => {
  const { result } = renderHook(() => useSession());
  act(() => saveSession('admin', session));
  expect(result.current).toEqual({
    sessionId: 'first', username: 'admin', absoluteExpiresAt: 'maximum expiry',
  });
  act(() => saveSession('other', { ...session, absoluteExpiresAt: 'later' }));
  expect(result.current.username).toBe('other');
  expect(result.current.absoluteExpiresAt).toBe('later');
  act(() => {
    localStorage.clear();
    window.dispatchEvent(new StorageEvent('storage', { key: null, storageArea: localStorage }));
  });
  expect(result.current.sessionId).toBeNull();
});

test('does not clear a newer session when an earlier logout completes', async () => {
  let resolveLogout: () => void = () => { throw new Error('Logout was not started'); };
  jest.spyOn(authApi, 'logout').mockImplementation(() => new Promise(resolve => { resolveLogout = resolve; }));
  saveSession('first user', session);
  const pending = logoutSession();
  saveSession('second user', { ...session, sessionId: 'second' });
  resolveLogout();
  expect(await pending).toBe(false);
  expect(localStorage.getItem('sessionId')).toBe('second');
  expect(localStorage.getItem('username')).toBe('second user');
});
