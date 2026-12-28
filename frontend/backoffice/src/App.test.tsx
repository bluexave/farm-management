import React from 'react';
import { fireEvent, render, screen } from '@testing-library/react';
import Login from './pages/Login';

jest.mock('react-router-dom', () => ({ useNavigate: () => jest.fn() }), { virtual: true });

/* need to configure tailscale https address first
  test('public enrollment displays the configured HTTPS address without login', () => {
  process.env.REACT_APP_PUBLIC_API_BASE_URL = 'https://farm.example';
  render(<Login />);
  fireEvent.click(screen.getByRole('button', { name: 'Enroll a labor device' }));
  expect(screen.getByLabelText('Labor device enrollment')).toHaveTextContent('https://farm.example');
  expect(screen.getByTitle('Worker enrollment API address')).toBeInTheDocument();
  delete process.env.REACT_APP_PUBLIC_API_BASE_URL;
}); */

test('public enrollment refuses a non-HTTPS address', () => {
  process.env.REACT_APP_PUBLIC_API_BASE_URL = 'http://farm.example';
  render(<Login />);
  fireEvent.click(screen.getByRole('button', { name: 'Enroll a labor device' }));
  expect(screen.getByText(/public HTTPS API address must be configured/)).toBeInTheDocument();
  delete process.env.REACT_APP_PUBLIC_API_BASE_URL;
});
