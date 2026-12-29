import React from 'react';
import { vi } from 'vitest';
import axios from 'axios';
import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { BlockedDevices } from './BlockedDevices';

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
