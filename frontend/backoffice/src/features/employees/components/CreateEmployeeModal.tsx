import React, { useState } from 'react';
import { CreateEmployeeRequest } from '../../../types/employee';

interface CreateEmployeeModalProps {
  error: string | null;
  submitting: boolean;
  onClose: () => void;
  onSubmit: (data: CreateEmployeeRequest) => Promise<boolean>;
}

export const CreateEmployeeModal: React.FC<CreateEmployeeModalProps> = ({ error, submitting, onClose, onSubmit }) => {
  const [data, setData] = useState<CreateEmployeeRequest>({ name: '', email: '', role: 'Labor' });

  const handleSubmit = async (event: React.FormEvent) => {
    event.preventDefault();
    if (await onSubmit(data)) onClose();
  };

  return (
    <div className="modal-overlay">
      <div className="modal" role="dialog" aria-modal="true" aria-labelledby="create-employee-title">
        <div className="modal-header">
          <h3 id="create-employee-title">Create New Employee</h3>
          <button className="btn-close" onClick={onClose} aria-label="Close create employee dialog">×</button>
        </div>
        <form onSubmit={handleSubmit} className="modal-body">
          {error && <div role="alert" className="alert alert-error">{error}</div>}
          <div className="form-group">
            <label htmlFor="create-name">Name *</label>
            <input id="create-name" type="text" value={data.name} onChange={event => setData({ ...data, name: event.target.value })} placeholder="Employee full name" required />
          </div>
          <div className="form-group">
            <label htmlFor="create-email">Email *</label>
            <input id="create-email" type="email" value={data.email} onChange={event => setData({ ...data, email: event.target.value })} placeholder="Employee email" required />
          </div>
          <div className="form-group">
            <label htmlFor="create-role">Role</label>
            <select id="create-role" value={data.role || 'Labor'} onChange={event => setData({ ...data, role: event.target.value === 'Admin' ? 'Admin' : 'Labor', username: '', password: '' })}>
              <option value="Labor">Labor</option>
              <option value="Admin">Admin</option>
            </select>
          </div>
          {data.role === 'Admin' && (
            <>
              <div className="form-group">
                <label htmlFor="create-username">Username *</label>
                <input id="create-username" type="text" autoComplete="off" required value={data.username || ''} onChange={event => setData({ ...data, username: event.target.value })} />
              </div>
              <div className="form-group">
                <label htmlFor="create-password">Password *</label>
                <input id="create-password" type="password" autoComplete="new-password" required value={data.password || ''} onChange={event => setData({ ...data, password: event.target.value })} />
              </div>
            </>
          )}
          <div className="modal-footer">
            <button type="button" onClick={onClose} className="btn-secondary">Cancel</button>
            <button type="submit" className="btn-primary" disabled={submitting}>Create</button>
          </div>
        </form>
      </div>
    </div>
  );
};
