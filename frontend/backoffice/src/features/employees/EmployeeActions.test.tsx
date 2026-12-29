import React from 'react';
import { vi } from 'vitest';
import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { EmployeeManagement } from './EmployeeManagement';
import { employeeApi } from '../../services/employee';
import { Employee } from '../../types/employee';

const mockNavigate = vi.fn();
vi.mock('react-router-dom', () => ({ useNavigate: () => mockNavigate }));
vi.mock('./components/BlockedDevices', () => ({ BlockedDevices: () => null }));

const worker: Employee = {
  id: 8, name: 'Worker', email: 'worker@farm.test', role: 'Labor', status: 'Locked',
  createdAt: '2026-01-01T00:00:00Z',
};

beforeEach(() => {
  localStorage.setItem('sessionId', 'test-session');
  jest.spyOn(employeeApi, 'listEmployees').mockResolvedValue([worker]);
});

afterEach(() => {
  jest.restoreAllMocks();
  localStorage.clear();
});

test('reactivates a worker without issuing a code', async () => {
  const update = jest.spyOn(employeeApi, 'updateEmployee').mockResolvedValue({ ...worker, status: 'Ready' });
  render(<EmployeeManagement />);
  userEvent.click(await screen.findByRole('button', { name: /Reactivate/ }));
  await waitFor(() => expect(update).toHaveBeenCalledWith(8, { status: 'Ready' }, 'test-session'));
  expect(await screen.findByText('Ready')).toBeInTheDocument();
});

test('restarts enrollment and reports an email failure', async () => {
  jest.spyOn(window, 'confirm').mockReturnValue(true);
  const update = jest.spyOn(employeeApi, 'updateEmployee').mockResolvedValue({
    ...worker, status: 'Initialized', enrollmentEmailStatus: 'Failed',
  });
  render(<EmployeeManagement />);
  userEvent.click(await screen.findByRole('button', { name: 'Restart enrollment' }));
  await waitFor(() => expect(update).toHaveBeenCalledWith(8, { resetEnrollment: true }, 'test-session'));
  expect(await screen.findByText(/Enrollment email failed/)).toBeInTheDocument();
  expect(screen.getByText('Initialized')).toBeInTheDocument();
});

test('does not restart enrollment when confirmation is cancelled', async () => {
  jest.spyOn(window, 'confirm').mockReturnValue(false);
  const update = jest.spyOn(employeeApi, 'updateEmployee');
  render(<EmployeeManagement />);
  userEvent.click(await screen.findByRole('button', { name: 'Restart enrollment' }));
  expect(update).not.toHaveBeenCalled();
});

test('locks an employee account', async () => {
  const manager: Employee = { ...worker, id: 9, name: 'Manager', role: 'Admin', status: 'Ready' };
  jest.spyOn(employeeApi, 'listEmployees').mockResolvedValue([manager]);
  const update = jest.spyOn(employeeApi, 'updateEmployee').mockResolvedValue({ ...manager, status: 'Locked' });
  render(<EmployeeManagement />);
  userEvent.click(await screen.findByRole('button', { name: /Lock/ }));
  await waitFor(() => expect(update).toHaveBeenCalledWith(9, { status: 'Locked' }, 'test-session'));
  expect(await screen.findByRole('button', { name: /Reactivate/ })).toBeInTheDocument();
  expect(screen.queryByRole('button', { name: 'Restart enrollment' })).not.toBeInTheDocument();
});
