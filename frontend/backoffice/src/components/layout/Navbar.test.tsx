import React from 'react';
import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { Dashboard } from '../../pages/Dashboard';
import { EmployeeManagement } from '../../features/employees/EmployeeManagement';
import { employeeApi } from '../../services/employee';

const mockNavigate = jest.fn();
jest.mock('react-router-dom', () => ({ useNavigate: () => mockNavigate }));

beforeEach(() => {
  mockNavigate.mockClear();
  localStorage.setItem('sessionId', 'session');
  localStorage.setItem('expiresAt', 'later');
  localStorage.setItem('username', 'admin');
});

afterEach(() => {
  jest.restoreAllMocks();
  localStorage.clear();
});

test('dashboard navigation opens employees and logout clears the session', () => {
  render(<Dashboard />);
  userEvent.click(screen.getByRole('button', { name: /Employees/ }));
  expect(mockNavigate).toHaveBeenCalledWith('/dashboard/employees');
  userEvent.click(screen.getByRole('button', { name: 'Logout' }));
  expect(mockNavigate).toHaveBeenCalledWith('/');
  expect(localStorage.getItem('sessionId')).toBeNull();
  expect(localStorage.getItem('expiresAt')).toBeNull();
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
  expect(mockNavigate).toHaveBeenCalledWith('/');
  expect(localStorage.getItem('sessionId')).toBeNull();
});
