import React from 'react';
import { vi } from 'vitest';
import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { CreateEmployeeModal } from './CreateEmployeeModal';
import { EditEmployeeModal } from './EditEmployeeModal';
import { Employee } from '../../../types/employee';

const employee: Employee = {
  id: 1, name: 'Worker', email: 'worker@farm.test', role: 'Labor', status: 'Ready',
  createdAt: '2026-01-01T00:00:00Z',
};

test('create form stays open on failure and resets when reopened', async () => {
  const submit = jest.fn().mockResolvedValue(false);
  const close = jest.fn();
  const { unmount } = render(<CreateEmployeeModal error="Create failed" submitting={false} onClose={close} onSubmit={submit} />);
  expect(screen.getByRole('dialog', { name: 'Create New Employee' })).toBeInTheDocument();
  userEvent.type(screen.getByLabelText('Name *'), 'Worker');
  userEvent.type(screen.getByLabelText('Email *'), 'worker@farm.test');
  userEvent.click(screen.getByRole('button', { name: 'Create' }));
  await waitFor(() => expect(submit).toHaveBeenCalled());
  expect(close).not.toHaveBeenCalled();
  expect(screen.getByRole('alert')).toHaveTextContent('Create failed');
  unmount();
  render(<CreateEmployeeModal error={null} submitting={false} onClose={close} onSubmit={submit} />);
  expect(screen.getByLabelText('Name *')).toHaveValue('');
});

test('edit form starts with employee values, remains open on failure and closes on success', async () => {
  const submit = jest.fn().mockResolvedValueOnce(false).mockResolvedValueOnce(true);
  const close = jest.fn();
  render(<EditEmployeeModal employee={employee} error="Update failed" submitting={false} onClose={close} onSubmit={submit} />);
  expect(screen.getByRole('dialog', { name: 'Edit Employee' })).toBeInTheDocument();
  expect(screen.getByLabelText('Name')).toHaveValue('Worker');
  expect(screen.getByLabelText('Email *')).toHaveValue('worker@farm.test');
  userEvent.clear(screen.getByLabelText('Name'));
  userEvent.type(screen.getByLabelText('Name'), 'New Name');
  userEvent.click(screen.getByRole('button', { name: 'Save Changes' }));
  await waitFor(() => expect(submit).toHaveBeenCalledWith(1, { name: 'New Name', email: 'worker@farm.test' }));
  expect(close).not.toHaveBeenCalled();
  userEvent.click(screen.getByRole('button', { name: 'Save Changes' }));
  await waitFor(() => expect(close).toHaveBeenCalledTimes(1));
});
