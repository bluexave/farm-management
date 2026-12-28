import React, { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { authApi } from '../../services/api';
import './Navbar.css';

interface NavbarProps {
  destination: string;
  destinationLabel: string;
}

export const Navbar: React.FC<NavbarProps> = ({ destination, destinationLabel }) => {
  const navigate = useNavigate();
  const [loggingOut, setLoggingOut] = useState(false);
  const [logoutError, setLogoutError] = useState('');

  const handleLogout = async () => {
    const sessionId = localStorage.getItem('sessionId');
    setLogoutError('');
    setLoggingOut(true);
    try {
      if (sessionId) await authApi.logout(sessionId);
    } catch {
      setLogoutError('Could not revoke the session. Check your connection and retry logout.');
      setLoggingOut(false);
      return;
    }

    localStorage.removeItem('sessionId');
    localStorage.removeItem('expiresAt');
    localStorage.removeItem('absoluteExpiresAt');
    localStorage.removeItem('username');
    navigate('/');
  };

  return (
    <nav className="navbar">
      <div className="navbar-content">
        <h1 className="navbar-title">🌾 SylvaOps</h1>
        <div className="nav-buttons">
          <button onClick={() => navigate(destination)} className="nav-link">
            {destinationLabel}
          </button>
          <button onClick={handleLogout} className="logout-button" disabled={loggingOut}>
            {loggingOut ? 'Logging out...' : 'Logout'}
          </button>
        </div>
      </div>
      {logoutError && <p role="alert">{logoutError}</p>}
    </nav>
  );
};
