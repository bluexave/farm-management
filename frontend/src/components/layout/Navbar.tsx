import React from 'react';
import { useNavigate } from 'react-router-dom';
import './Navbar.css';

interface NavbarProps {
  destination: string;
  destinationLabel: string;
}

export const Navbar: React.FC<NavbarProps> = ({ destination, destinationLabel }) => {
  const navigate = useNavigate();

  const handleLogout = () => {
    localStorage.removeItem('sessionId');
    localStorage.removeItem('expiresAt');
    localStorage.removeItem('username');
    navigate('/');
  };

  return (
    <nav className="navbar">
      <div className="navbar-content">
        <h1 className="navbar-title">🌾 Farm Management</h1>
        <div className="nav-buttons">
          <button onClick={() => navigate(destination)} className="nav-link">
            {destinationLabel}
          </button>
          <button onClick={handleLogout} className="logout-button">
            Logout
          </button>
        </div>
      </div>
    </nav>
  );
};
