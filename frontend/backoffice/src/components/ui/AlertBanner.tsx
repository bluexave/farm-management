import React from 'react';
import './AlertBanner.css';

interface AlertBannerProps {
  type: 'error' | 'success';
  message: string;
  onDismiss: () => void;
}

export const AlertBanner: React.FC<AlertBannerProps> = ({ type, message, onDismiss }) => (
  <div className={`alert alert-${type}`}>
    <span className="alert-icon">{type === 'error' ? '❌' : '✅'}</span>
    <span>{message}</span>
    <button className="alert-close" onClick={onDismiss} aria-label={`Dismiss ${type} message`}>
      ×
    </button>
  </div>
);
