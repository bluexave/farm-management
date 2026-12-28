import React, { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { authApi } from '../services/api';
import { QRCodeSVG } from 'qrcode.react';
import { API_BASE_URL, publicApiAddress } from '../services/configuration';
import './Login.css';

export const Login: React.FC = () => {
  const [username, setUsername] = useState('');
  const [password, setPassword] = useState('');
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(false);
  const [showEnrollment, setShowEnrollment] = useState(false);
  const apiAddress = publicApiAddress();
  const navigate = useNavigate();

  const handleLogin = async (e: React.FormEvent) => {
    e.preventDefault();
    setError('');
    setLoading(true);

    try {
      const response = await authApi.login(username, password);
      localStorage.setItem('sessionId', response.sessionId);
      localStorage.setItem('expiresAt', response.expiresAt);
      localStorage.setItem('absoluteExpiresAt', response.absoluteExpiresAt);
      localStorage.setItem('username', username);
      navigate('/dashboard');
    } catch (err: any) {
      setError(err.message || 'Login failed. Please try again.');
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="login-container">
      <div className="login-box">
        <h1>🌾 SylvaOps</h1>
        <p className="subtitle">Admin Login</p>

        <form onSubmit={handleLogin}>
          <div className="form-group">
            <label htmlFor="username">Username</label>
            <input
              id="username"
              type="text"
              placeholder="Enter your username"
              value={username}
              onChange={(e) => setUsername(e.target.value)}
              disabled={loading}
              autoFocus
            />
          </div>

          <div className="form-group">
            <label htmlFor="password">Password</label>
            <input
              id="password"
              type="password"
              placeholder="Enter your password"
              value={password}
              onChange={(e) => setPassword(e.target.value)}
              disabled={loading}
            />
          </div>

          {error && <div className="error-message">{error}</div>}

          <button type="submit" disabled={loading} className="login-button">
            {loading ? 'Logging in...' : 'Login'}
          </button>
        </form>

        <button type="button" onClick={() => setShowEnrollment(!showEnrollment)}>
          {showEnrollment ? 'Hide device enrollment' : 'Enroll a labor device'}
        </button>
        {showEnrollment && (
          <section aria-label="Labor device enrollment">
            {apiAddress ? (
              <>
                <p>Open the worker app and scan this QR code from another screen. Enter the code sent to your email in the app.</p>
                <QRCodeSVG value={apiAddress} title="SylvaLens enrollment API address" />
                <p>API address: <code>{apiAddress}</code></p>
              </>
            ) : <p>A public HTTPS API address must be configured before enrollment.</p>}
          </section>
        )}

        <div className="api-status">
          <p>Backend API: <code>{API_BASE_URL}</code></p>
        </div>
      </div>
    </div>
  );
};

export default Login;
