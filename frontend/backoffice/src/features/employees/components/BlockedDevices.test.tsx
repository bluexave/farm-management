import React from 'react';
import { vi } from 'vitest';
import axios from 'axios';
import { act, fireEvent, render, screen, waitFor } from '@testing-library/react';
import { BlockedDevices } from './BlockedDevices';
import { saveSession } from '../../../services/session';

test('admin can unblock the fingerprint shown on the phone', async () => {
  localStorage.setItem('sessionId', 'test-session');
  const list = jest.spyOn(axios, 'get').mockResolvedValue({ data: ['ABC123'] });
  const unblock = jest.spyOn(axios, 'delete').mockResolvedValue({});
  render(<BlockedDevices />);
  expect(await screen.findByText('ABC123')).toBeInTheDocument();
  fireEvent.click(screen.getByRole('button', { name: 'Unblock' }));
  await waitFor(() => expect(unblock).toHaveBeenCalledWith(
    expect.stringContaining('/auth/worker/blocked/ABC123'),
    { headers: { 'X-Session-Id': 'test-session' } },
  ));
  expect(await screen.findByText('No blocked devices.')).toBeInTheDocument();
  list.mockRestore();
  unblock.mockRestore();
  localStorage.clear();
});

test('reloads blocked devices when the session changes', async () => {
  localStorage.setItem('sessionId', 'first');
  const list = jest.spyOn(axios, 'get')
    .mockResolvedValueOnce({ data: ['OLD'] })
    .mockResolvedValueOnce({ data: ['NEW'] });
  render(<BlockedDevices />);
  expect(await screen.findByText('OLD')).toBeInTheDocument();
  act(() => saveSession('admin', {
    sessionId: 'second', expiresAt: 'later', absoluteExpiresAt: 'later',
  }));
  expect(await screen.findByText('NEW')).toBeInTheDocument();
  expect(screen.queryByText('OLD')).not.toBeInTheDocument();
  expect(list).toHaveBeenLastCalledWith(
    expect.stringContaining('/auth/worker/blocked'),
    { headers: { 'X-Session-Id': 'second' } },
  );
  list.mockRestore();
  localStorage.clear();
});
