import { act, renderHook, waitFor } from '@testing-library/react';
import { vi } from 'vitest';
import { employeeApi } from '../../../services/employee';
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
  jest.spyOn(employeeApi, 'updateEmployee').mockRejectedValue(new Error('Session expired'));
  const { result } = renderHook(() => useEmployees());
  await waitFor(() => expect(result.current.loading).toBe(false));
  await act(async () => { expect(await result.current.editEmployee(1, { name: 'Changed' })).toBe(false); });
  expect(result.current.error).toBe('Session expired');
  expect(localStorage.getItem('sessionId')).toBeNull();
  expect(mockNavigate).toHaveBeenCalledWith('/');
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
