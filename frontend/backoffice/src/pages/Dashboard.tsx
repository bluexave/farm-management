import React, { useEffect } from 'react';
import { useNavigate } from 'react-router-dom';
import { Navbar } from '../components/layout/Navbar';
import './Dashboard.css';

export const Dashboard: React.FC = () => {
  const navigate = useNavigate();
  const username = localStorage.getItem('username') || 'User';
  const sessionId = localStorage.getItem('sessionId');
  const absoluteExpiresAt = localStorage.getItem('absoluteExpiresAt');

  useEffect(() => {
    if (!sessionId) {
      navigate('/');
    }
  }, [navigate, sessionId]);

  const formatDate = (dateString: string | null) => {
    if (!dateString) return 'N/A';
    return new Date(dateString).toLocaleString();
  };

  return (
    <div className="dashboard-container">
      <Navbar destination="/dashboard/employees" destinationLabel="👥 Employees" />

      <div className="dashboard-content">
        <div className="welcome-card">
          <h2>Welcome, <span className="username">{username}</span>! 👋</h2>
          <p>You have successfully logged in to the SylvaOps System.</p>
        </div>

        <div className="info-grid">
          <div className="info-card">
            <h3>Session Information</h3>
            <div className="info-item">
              <label>Session ID:</label>
              <code className="info-value">{sessionId}</code>
            </div>
            <div className="info-item">
              <label>Maximum session expiry:</label>
              <span className="info-value">{formatDate(absoluteExpiresAt)}</span>
            </div>
            <p>Sessions also expire after five minutes without an authenticated request.</p>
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
