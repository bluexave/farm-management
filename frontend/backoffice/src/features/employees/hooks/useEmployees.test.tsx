import { StrictMode } from 'react';
import { act, renderHook, waitFor } from '@testing-library/react';
import { vi } from 'vitest';
import { employeeApi, SessionExpiredError } from '../../../services/employee';
import { saveSession } from '../../../services/session';
import { Employee } from '../../../types/employee';
import { useEmployees } from './useEmployees';

const mockNavigate = vi.fn();
vi.mock('react-router-dom', () => ({ useNavigate: () => mockNavigate }));

const employee: Employee = {
  id: 1, name: 'Worker', email: 'worker@farm.test', role: 'Labor', status: 'Ready',
  createdAt: '2026-01-01T00:00:00Z',
};

beforeEach(() => {
  localStorage.setItem('sessionId', 'test-session');
  mockNavigate.mockClear();
  jest.spyOn(employeeApi, 'listEmployees').mockResolvedValue([employee]);
});

afterEach(() => {
  jest.restoreAllMocks();
  jest.useRealTimers();
  localStorage.clear();
});

test('reports loading errors', async () => {
  jest.spyOn(employeeApi, 'listEmployees').mockRejectedValue(new Error('Load failed'));
  const { result } = renderHook(() => useEmployees());
  await waitFor(() => expect(result.current.loading).toBe(false));
  expect(result.current.error).toBe('Load failed');
});

test('redirects and removes the session when a mutation expires', async () => {
  localStorage.setItem('username', 'admin');
  localStorage.setItem('absoluteExpiresAt', 'later');
  jest.spyOn(employeeApi, 'updateEmployee').mockRejectedValue(new SessionExpiredError());
  const { result } = renderHook(() => useEmployees());
  await waitFor(() => expect(result.current.loading).toBe(false));
  await act(async () => { expect(await result.current.editEmployee(1, { name: 'Changed' })).toBe(false); });
  expect(result.current.error).toBe('Session expired, please login again');
  expect(localStorage.getItem('sessionId')).toBeNull();
  expect(localStorage.getItem('username')).toBeNull();
  expect(localStorage.getItem('absoluteExpiresAt')).toBeNull();
  expect(mockNavigate).toHaveBeenCalledWith('/');
});

test('does not treat an unrelated error mentioning expiry as an expired session', async () => {
  jest.spyOn(employeeApi, 'updateEmployee').mockRejectedValue(new Error('Enrollment code expired'));
  const { result } = renderHook(() => useEmployees());
  await waitFor(() => expect(result.current.loading).toBe(false));
  await act(async () => { await result.current.editEmployee(1, { name: 'Changed' }); });
  expect(result.current.error).toBe('Enrollment code expired');
  expect(localStorage.getItem('sessionId')).toBe('test-session');
  expect(mockNavigate).not.toHaveBeenCalledWith('/');
});

test('ignores a stale employee load after the session changes', async () => {
  let rejectOld: (error: Error) => void = () => { throw new Error('Load was not started'); };
  jest.spyOn(employeeApi, 'listEmployees')
    .mockImplementationOnce(() => new Promise((_, reject) => { rejectOld = reject; }))
    .mockResolvedValueOnce([employee]);
  const { result } = renderHook(() => useEmployees());
  act(() => saveSession('new user', {
    sessionId: 'new-session', expiresAt: 'later', absoluteExpiresAt: 'later',
  }));
  await waitFor(() => expect(result.current.employees).toEqual([employee]));
  await act(async () => { rejectOld(new SessionExpiredError()); });
  expect(result.current.error).toBeNull();
  expect(localStorage.getItem('sessionId')).toBe('new-session');
  expect(mockNavigate).not.toHaveBeenCalledWith('/');
});

test('ignores the first load after Strict Mode restarts the effect', async () => {
  let resolveFirst: (value: Employee[]) => void = () => { throw new Error('Load was not started'); };
  jest.spyOn(employeeApi, 'listEmployees')
    .mockImplementationOnce(() => new Promise(resolve => { resolveFirst = resolve; }))
    .mockResolvedValueOnce([employee]);
  const { result } = renderHook(() => useEmployees(), { wrapper: StrictMode });
  await waitFor(() => expect(result.current.employees).toEqual([employee]));
  await act(async () => { resolveFirst([{ ...employee, name: 'Stale' }]); });
  expect(result.current.employees).toEqual([employee]);
});

test('ignores a mutation that completes after the session changes', async () => {
  let resolveUpdate: (value: Employee) => void = () => { throw new Error('Update was not started'); };
  jest.spyOn(employeeApi, 'updateEmployee').mockImplementation(() => new Promise(resolve => { resolveUpdate = resolve; }));
  const { result } = renderHook(() => useEmployees());
  await waitFor(() => expect(result.current.loading).toBe(false));
  let pending: Promise<boolean>;
  act(() => { pending = result.current.editEmployee(1, { name: 'Old session' }); });
  act(() => saveSession('new user', {
    sessionId: 'new-session', expiresAt: 'later', absoluteExpiresAt: 'later',
  }));
  await waitFor(() => expect(result.current.loading).toBe(false));
  await act(async () => {
    resolveUpdate({ ...employee, name: 'Old session' });
    expect(await pending).toBe(false);
  });
  expect(result.current.employees).toEqual([employee]);
  expect(result.current.success).toBeNull();
  expect(result.current.submitting).toBe(false);
});

test('replaces success timers and clears them on dismissal and unmount', async () => {
  jest.spyOn(employeeApi, 'updateEmployee').mockResolvedValue(employee);
  const { result, unmount } = renderHook(() => useEmployees());
  await waitFor(() => expect(result.current.loading).toBe(false));
  jest.useFakeTimers();
  const schedule = jest.spyOn(globalThis, 'setTimeout');
  const cancel = jest.spyOn(globalThis, 'clearTimeout');
  await act(async () => { await result.current.editEmployee(1, { name: 'First' }); });
  act(() => { jest.advanceTimersByTime(2000); });
  await act(async () => { await result.current.updateEmployeeAction(employee, { status: 'Locked' }); });
  expect(result.current.success).toBe('Worker updated.');
  act(() => { jest.advanceTimersByTime(1000); });
  expect(result.current.success).toBe('Worker updated.');
  act(() => { jest.advanceTimersByTime(2000); });
  expect(result.current.success).toBeNull();
  await act(async () => { await result.current.editEmployee(1, { name: 'Again' }); });
  const dismissedTimer = schedule.mock.results[schedule.mock.calls.map((call: unknown[]) => call[1]).lastIndexOf(3000)].value;
  act(() => { result.current.dismissSuccess(); });
  expect(cancel).toHaveBeenCalledWith(dismissedTimer);
  await act(async () => { await result.current.editEmployee(1, { name: 'Last' }); });
  const unmountedTimer = schedule.mock.results[schedule.mock.calls.map((call: unknown[]) => call[1]).lastIndexOf(3000)].value;
  unmount();
  expect(cancel).toHaveBeenCalledWith(unmountedTimer);
});

test('does not schedule a success timer when a mutation completes after unmount', async () => {
  let resolveUpdate: (value: Employee) => void = () => { throw new Error('Update was not started'); };
  jest.spyOn(employeeApi, 'updateEmployee').mockImplementation(() => new Promise(resolve => { resolveUpdate = resolve; }));
  const { result, unmount } = renderHook(() => useEmployees());
  await waitFor(() => expect(result.current.loading).toBe(false));
  jest.useFakeTimers();
  const schedule = jest.spyOn(globalThis, 'setTimeout');
  let pending: Promise<boolean>;
  act(() => { pending = result.current.editEmployee(1, { name: 'Updated' }); });
  unmount();
  await act(async () => { resolveUpdate(employee); await pending; });
  expect(schedule.mock.calls.filter((call: unknown[]) => call[1] === 3000)).toHaveLength(0);
});
