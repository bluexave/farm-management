import React from 'react';
import { Employee, UpdateEmployeeRequest } from '../../../types/employee';

interface EmployeeListProps {
  employees: Employee[];
  submitting: boolean;
  onEdit: (employee: Employee) => void;
  onUpdate: (employee: Employee, updates: UpdateEmployeeRequest) => void;
}

export const EmployeeList: React.FC<EmployeeListProps> = ({ employees, submitting, onEdit, onUpdate }) => {
  if (employees.length === 0) {
    return <div className="empty-state"><p>No employees yet. Create one to get started!</p></div>;
  }

  return (
    <div className="table-container">
      <table className="employees-table">
        <thead>
          <tr><th>ID</th><th>Name</th><th>Email</th><th>Role</th><th>Status</th><th>Created</th><th>Actions</th></tr>
        </thead>
        <tbody>
          {employees.map(employee => (
            <tr key={employee.id}>
              <td>{employee.id}</td>
              <td>{employee.name}</td>
              <td>{employee.email || '-'}</td>
              <td><span className={`badge badge-${employee.role.toLowerCase()}`}>{employee.role}</span></td>
              <td><span className={`badge badge-${employee.status.toLowerCase()}`}>{employee.status}</span></td>
              <td>{new Date(employee.createdAt).toLocaleDateString()}</td>
              <td className="actions">
                <button onClick={() => onEdit(employee)} className="btn-sm btn-secondary" title="Edit employee">✏️ Edit</button>
                <button
                  onClick={() => onUpdate(employee, { status: employee.status === 'Locked' ? 'Ready' : 'Locked' })}
                  className={`btn-sm ${employee.status !== 'Locked' ? 'btn-warning' : 'btn-success'}`}
                  title={employee.status !== 'Locked' ? 'Lock employee' : 'Reactivate employee'}
                  disabled={submitting}
                >
                  {employee.status !== 'Locked' ? '🔒 Lock' : '🔓 Reactivate'}
                </button>
                {employee.role === 'Labor' && (
                  <button onClick={() => onUpdate(employee, { resetEnrollment: true })} className="btn-sm btn-warning" disabled={submitting}>
                    Restart enrollment
                  </button>
                )}
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
};
