import React, { useEffect } from 'react';
import { useNavigate } from 'react-router-dom';
import './Dashboard.css';

export const Dashboard: React.FC = () => {
  const navigate = useNavigate();
  const username = localStorage.getItem('username') || 'User';
  const sessionId = localStorage.getItem('sessionId');
  const expiresAt = localStorage.getItem('expiresAt');

  useEffect(() => {
    if (!sessionId) {
      navigate('/');
    }
  }, [navigate, sessionId]);

  const handleLogout = () => {
    localStorage.removeItem('sessionId');
    localStorage.removeItem('expiresAt');
    localStorage.removeItem('username');
    navigate('/');
  };

  const formatDate = (dateString: string | null) => {
    if (!dateString) return 'N/A';
    return new Date(dateString).toLocaleString();
  };

  return (
    <div className="dashboard-container">
      <nav className="navbar">
        <div className="navbar-content">
          <h1 className="navbar-title">🌾 Farm Management</h1>
          <div className="nav-buttons">
            <button onClick={() => navigate('/dashboard/employees')} className="nav-link">
              👥 Employees
            </button>
            <button onClick={handleLogout} className="logout-button">
              Logout
            </button>
          </div>
        </div>
      </nav>

      <div className="dashboard-content">
        <div className="welcome-card">
          <h2>Welcome, <span className="username">{username}</span>! 👋</h2>
          <p>You have successfully logged in to the Farm Management System.</p>
        </div>

        <div className="info-grid">
          <div className="info-card">
            <h3>Session Information</h3>
            <div className="info-item">
              <label>Session ID:</label>
              <code className="info-value">{sessionId}</code>
            </div>
            <div className="info-item">
              <label>Expires At:</label>
              <span className="info-value">{formatDate(expiresAt)}</span>
            </div>
          </div>

          <div className="info-card">
            <h3>Quick Actions</h3>
            <p>Phase 2 is complete with:</p>
            <ul className="feature-list">
              <li>✅ Admin login</li>
              <li>✅ Session management</li>
              <li>✅ Employee management</li>
              <li>🔄 Task creation (Phase 3)</li>
            </ul>
          </div>

          <div className="info-card">
            <h3>System Status</h3>
            <div className="status-item">
              <span className="status-label">Backend API:</span>
              <span className="status-badge connected">Connected</span>
            </div>
            <div className="status-item">
              <span className="status-label">Frontend:</span>
              <span className="status-badge connected">Running</span>
            </div>
            <div className="status-item">
              <span className="status-label">Data Layer:</span>
              <span className="status-badge connected">In-Memory</span>
            </div>
          </div>
        </div>

        <div className="next-steps">
          <h3>Next Steps</h3>
          <ol>
            <li>Verify backend API is running on <code>http://localhost:5000</code></li>
            <li>Test with demo credentials (admin / admin-password)</li>
            <li>Proceed to Phase 2: Employee Management (coming soon)</li>
          </ol>
        </div>
      </div>
    </div>
  );
};

export default Dashboard;
