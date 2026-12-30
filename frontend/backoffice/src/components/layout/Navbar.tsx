import React, { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { logoutSession } from '../../services/session';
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
    setLogoutError('');
    setLoggingOut(true);
    try {
      const loggedOut = await logoutSession();
      if (loggedOut) navigate('/');
      else setLoggingOut(false);
    } catch {
      setLogoutError('Could not revoke the session. Check your connection and retry logout.');
      setLoggingOut(false);
      return;
    }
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
