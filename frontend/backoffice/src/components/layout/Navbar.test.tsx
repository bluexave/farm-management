import React from 'react';
import { vi } from 'vitest';
import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { Dashboard } from '../../pages/Dashboard';
import { EmployeeManagement } from '../../features/employees/EmployeeManagement';
import { employeeApi } from '../../services/employee';
import { authApi } from '../../services/api';

const mockNavigate = vi.fn();
vi.mock('react-router-dom', () => ({ useNavigate: () => mockNavigate }));
vi.mock('../../features/employees/components/BlockedDevices', () => ({
  BlockedDevices: () => null,
}));

beforeEach(() => {
  mockNavigate.mockClear();
  localStorage.setItem('sessionId', 'session');
  localStorage.setItem('expiresAt', 'later');
  localStorage.setItem('absoluteExpiresAt', 'later');
  localStorage.setItem('username', 'admin');
  jest.spyOn(authApi, 'logout').mockResolvedValue();
});

afterEach(() => {
  jest.restoreAllMocks();
  localStorage.clear();
});

test('dashboard navigation opens employees and logout revokes and clears the session', async () => {
  render(<Dashboard />);
  userEvent.click(screen.getByRole('button', { name: /Employees/ }));
  expect(mockNavigate).toHaveBeenCalledWith('/dashboard/employees');
  userEvent.click(screen.getByRole('button', { name: 'Logout' }));
  expect(authApi.logout).toHaveBeenCalledWith('session');
  await waitFor(() => expect(mockNavigate).toHaveBeenCalledWith('/'));
  expect(localStorage.getItem('sessionId')).toBeNull();
  expect(localStorage.getItem('expiresAt')).toBeNull();
  expect(localStorage.getItem('absoluteExpiresAt')).toBeNull();
  expect(localStorage.getItem('username')).toBeNull();
});

test('employee navigation is available during loading and after loading', async () => {
  jest.spyOn(employeeApi, 'listEmployees').mockResolvedValue([]);
  render(<EmployeeManagement />);
  expect(screen.getByText('Loading employees...')).toBeInTheDocument();
  userEvent.click(screen.getByRole('button', { name: 'Dashboard' }));
  expect(mockNavigate).toHaveBeenCalledWith('/dashboard');
  await screen.findByText('No employees yet. Create one to get started!');
  userEvent.click(screen.getByRole('button', { name: 'Logout' }));
  await waitFor(() => expect(mockNavigate).toHaveBeenCalledWith('/'));
  expect(localStorage.getItem('sessionId')).toBeNull();
});

test('failed logout keeps the session and offers a retry', async () => {
  jest.spyOn(authApi, 'logout').mockRejectedValueOnce(new Error('Network error'));
  render(<Dashboard />);
  userEvent.click(screen.getByRole('button', { name: 'Logout' }));
  expect(await screen.findByRole('alert')).toHaveTextContent('Could not revoke the session');
  expect(localStorage.getItem('sessionId')).toBe('session');
  expect(mockNavigate).not.toHaveBeenCalledWith('/');
  userEvent.click(screen.getByRole('button', { name: 'Logout' }));
  await waitFor(() => expect(mockNavigate).toHaveBeenCalledWith('/'));
  expect(localStorage.getItem('sessionId')).toBeNull();
});
