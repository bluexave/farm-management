import React from 'react';
import { vi } from 'vitest';
import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { EmployeeManagement } from './EmployeeManagement';
import { employeeApi } from '../../services/employee';

const mockNavigate = vi.fn();
vi.mock('react-router-dom', () => ({ useNavigate: () => mockNavigate }));
vi.mock('./components/BlockedDevices', () => ({ BlockedDevices: () => null }));

beforeEach(() => {
  localStorage.setItem('sessionId', 'test-session');
  jest.spyOn(employeeApi, 'listEmployees').mockResolvedValue([]);
});

afterEach(() => {
  jest.restoreAllMocks();
  localStorage.clear();
});

test('creates a labor employee and reports email delivery', async () => {
  const create = jest.spyOn(employeeApi, 'createEmployee').mockResolvedValue({
    id: 5, name: 'Worker', email: 'worker@farm.test', role: 'Labor', status: 'Initialized',
    createdAt: '2026-01-01T00:00:00Z', enrollmentEmailStatus: 'Sent',
  });
  render(<EmployeeManagement />);
  userEvent.click(await screen.findByText('+ Create Employee'));
  expect(screen.getByRole('dialog', { name: 'Create New Employee' })).toBeInTheDocument();
  userEvent.type(screen.getByLabelText('Name *'), 'Worker');
  userEvent.type(screen.getByLabelText('Email *'), 'worker@farm.test');
  userEvent.click(screen.getByRole('button', { name: 'Create' }));

  await waitFor(() => expect(create).toHaveBeenCalledWith(
    { name: 'Worker', email: 'worker@farm.test', role: 'Labor' }, 'test-session'
  ));
  expect(await screen.findByText(/Enrollment email accepted for delivery/)).toBeInTheDocument();
  expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
  expect(screen.getByText('Initialized')).toBeInTheDocument();
});

test('requests credentials when creating an admin', async () => {
  const create = jest.spyOn(employeeApi, 'createEmployee').mockResolvedValue({
    id: 6, name: 'Manager', email: 'manager@farm.test', role: 'Admin', status: 'Ready',
    createdAt: '2026-01-01T00:00:00Z',
  });
  render(<EmployeeManagement />);
  userEvent.click(await screen.findByText('+ Create Employee'));
  userEvent.type(screen.getByLabelText('Name *'), 'Manager');
  userEvent.type(screen.getByLabelText('Email *'), 'manager@farm.test');
  fireEvent.change(screen.getByLabelText('Role'), { target: { value: 'Admin' } });
  userEvent.type(screen.getByLabelText('Username *'), 'manager');
  userEvent.type(screen.getByLabelText('Password *'), 'password');
  userEvent.click(screen.getByRole('button', { name: 'Create' }));

  await waitFor(() => expect(create).toHaveBeenCalledWith(
    { name: 'Manager', email: 'manager@farm.test', role: 'Admin', username: 'manager', password: 'password' }, 'test-session'
  ));
  expect((await screen.findAllByText('Ready')).length).toBeGreaterThan(0);
});

test('keeps the edit dialog open on failure and closes it after a successful retry', async () => {
  const employee = {
    id: 8, name: 'Worker', email: 'worker@farm.test', role: 'Labor' as const, status: 'Ready' as const,
    createdAt: '2026-01-01T00:00:00Z',
  };
  jest.spyOn(employeeApi, 'listEmployees').mockResolvedValue([employee]);
  const update = jest.spyOn(employeeApi, 'updateEmployee')
    .mockRejectedValueOnce(new Error('Update failed'))
    .mockResolvedValueOnce({ ...employee, name: 'Updated Worker' });
  render(<EmployeeManagement />);
  userEvent.click(await screen.findByRole('button', { name: /Edit/ }));
  expect(screen.getByRole('dialog', { name: 'Edit Employee' })).toBeInTheDocument();
  userEvent.clear(screen.getByLabelText('Name'));
  userEvent.type(screen.getByLabelText('Name'), 'Updated Worker');
  userEvent.click(screen.getByRole('button', { name: 'Save Changes' }));
  expect(await screen.findByRole('alert')).toHaveTextContent('Update failed');
  expect(screen.getByRole('dialog', { name: 'Edit Employee' })).toBeInTheDocument();
  userEvent.click(screen.getByRole('button', { name: 'Save Changes' }));
  expect(await screen.findByText('Updated Worker')).toBeInTheDocument();
  expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
  expect(update).toHaveBeenLastCalledWith(8, { name: 'Updated Worker', email: 'worker@farm.test' }, 'test-session');
});

