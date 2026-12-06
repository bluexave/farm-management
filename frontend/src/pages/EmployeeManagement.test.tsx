import React from 'react';
import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { EmployeeManagement } from './EmployeeManagement';
import { employeeApi } from '../services/employee';

const mockNavigate = jest.fn();
jest.mock('react-router-dom', () => ({ useNavigate: () => mockNavigate }));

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

test('reactivates a worker with the same phone without issuing a code', async () => {
  jest.spyOn(employeeApi, 'listEmployees').mockResolvedValue([{
    id: 8, name: 'Worker', email: 'worker@farm.test', role: 'Labor', status: 'Locked',
    createdAt: '2026-01-01T00:00:00Z',
  }]);
  const update = jest.spyOn(employeeApi, 'updateEmployee').mockResolvedValue({
    id: 8, name: 'Worker', email: 'worker@farm.test', role: 'Labor', status: 'Ready',
    createdAt: '2026-01-01T00:00:00Z',
  });
  render(<EmployeeManagement />);
  userEvent.click(await screen.findByRole('button', { name: /Reactivate/ }));
  await waitFor(() => expect(update).toHaveBeenCalledWith(
    8, { status: 'Ready' }, 'test-session'
  ));
  expect((await screen.findAllByText('Ready')).length).toBeGreaterThan(0);
  expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
});

test('restarts enrollment and reports an email failure', async () => {
  jest.spyOn(employeeApi, 'listEmployees').mockResolvedValue([{
    id: 7, name: 'Worker', email: 'worker@farm.test', role: 'Labor', status: 'Locked',
    createdAt: '2026-01-01T00:00:00Z',
  }]);
  jest.spyOn(window, 'confirm').mockReturnValue(true);
  const update = jest.spyOn(employeeApi, 'updateEmployee').mockResolvedValue({
    id: 7, name: 'Worker', email: 'worker@farm.test', role: 'Labor', status: 'Initialized',
    createdAt: '2026-01-01T00:00:00Z', enrollmentEmailStatus: 'Failed',
  });
  render(<EmployeeManagement />);
  userEvent.click(await screen.findByRole('button', { name: 'Restart enrollment' }));

  await waitFor(() => expect(update).toHaveBeenCalledWith(
    7, { resetEnrollment: true }, 'test-session'
  ));
  expect(await screen.findByText(/Enrollment email failed/)).toBeInTheDocument();
  expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
});

test('locks an employee account', async () => {
  jest.spyOn(employeeApi, 'listEmployees').mockResolvedValue([{
    id: 9, name: 'Manager', email: 'manager@farm.test', role: 'Admin', status: 'Ready',
    createdAt: '2026-01-01T00:00:00Z',
  }]);
  const update = jest.spyOn(employeeApi, 'updateEmployee').mockResolvedValue({
    id: 9, name: 'Manager', email: 'manager@farm.test', role: 'Admin', status: 'Locked',
    createdAt: '2026-01-01T00:00:00Z',
  });
  render(<EmployeeManagement />);
  userEvent.click(await screen.findByRole('button', { name: /Lock/ }));
  await waitFor(() => expect(update).toHaveBeenCalledWith(9, { status: 'Locked' }, 'test-session'));
  expect(await screen.findByRole('button', { name: /Reactivate/ })).toBeInTheDocument();
});
