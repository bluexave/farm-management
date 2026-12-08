import React, { useState } from 'react';
import { Employee, UpdateEmployeeRequest } from '../../../types/employee';

interface EditEmployeeModalProps {
  employee: Employee;
  error: string | null;
  submitting: boolean;
  onClose: () => void;
  onSubmit: (id: number, data: UpdateEmployeeRequest) => Promise<boolean>;
}

export const EditEmployeeModal: React.FC<EditEmployeeModalProps> = ({ employee, error, submitting, onClose, onSubmit }) => {
  const [data, setData] = useState<UpdateEmployeeRequest>({ name: employee.name, email: employee.email || '' });

  const handleSubmit = async (event: React.FormEvent) => {
    event.preventDefault();
    if (await onSubmit(employee.id, data)) onClose();
  };

  return (
    <div className="modal-overlay">
      <div className="modal" role="dialog" aria-modal="true" aria-labelledby="edit-employee-title">
        <div className="modal-header">
          <h3 id="edit-employee-title">Edit Employee</h3>
          <button className="btn-close" onClick={onClose} aria-label="Close edit employee dialog">×</button>
        </div>
        <form onSubmit={handleSubmit} className="modal-body">
          {error && <div role="alert" className="alert alert-error">{error}</div>}
          <div className="form-group">
            <label htmlFor="edit-name">Name</label>
            <input id="edit-name" type="text" value={data.name || ''} onChange={event => setData({ ...data, name: event.target.value })} placeholder="Employee full name" />
          </div>
          <div className="form-group">
            <label htmlFor="edit-email">Email *</label>
            <input id="edit-email" type="email" value={data.email || ''} onChange={event => setData({ ...data, email: event.target.value })} placeholder="Employee email" required />
          </div>
          <div className="modal-footer">
            <button type="button" onClick={onClose} className="btn-secondary">Cancel</button>
            <button type="submit" className="btn-primary" disabled={submitting}>Save Changes</button>
          </div>
        </form>
      </div>
    </div>
  );
};
