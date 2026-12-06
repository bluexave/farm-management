import React, { useEffect, useState, useCallback } from 'react';
import { useNavigate } from 'react-router-dom';
import { employeeApi } from '../services/employee';
import { Employee, CreateEmployeeRequest, UpdateEmployeeRequest } from '../types/employee';
import './EmployeeManagement.css';

export const EmployeeManagement: React.FC = () => {
  const navigate = useNavigate();
  const [employees, setEmployees] = useState<Employee[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);

  const sessionId = localStorage.getItem('sessionId');

  // Modal states
  const [showCreateModal, setShowCreateModal] = useState(false);
  const [showEditModal, setShowEditModal] = useState(false);
  const [editingId, setEditingId] = useState<number | null>(null);

  // Form states
  const [formData, setFormData] = useState<CreateEmployeeRequest>({
    name: '',
    email: '',
    role: 'Labor',
  });

  const [editFormData, setEditFormData] = useState<UpdateEmployeeRequest>({
    name: '',
    email: '',
    isActive: true,
  });

  // Check authentication
  const loadEmployees = useCallback(async () => {
    if (!sessionId) return;

    try {
      setLoading(true);
      setError(null);
      const data = await employeeApi.listEmployees(sessionId);
      setEmployees(data);
    } catch (err) {
      const message = err instanceof Error ? err.message : 'Failed to load employees';
      setError(message);
      if (message.includes('expired')) {
        localStorage.removeItem('sessionId');
        navigate('/');
      }
    } finally {
      setLoading(false);
    }
  }, [sessionId, navigate]);

  useEffect(() => {
    if (!sessionId) {
      navigate('/');
    } else {
      loadEmployees();
    }
  }, [sessionId, navigate, loadEmployees]);

  const handleCreateSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!sessionId) return;

    try {
      setError(null);
      const newEmployee = await employeeApi.createEmployee(formData, sessionId);
      setEmployees([...employees, newEmployee]);
      setSuccess('Employee created successfully');
      setFormData({ name: '', email: '', role: 'Labor' });
      setShowCreateModal(false);
      setTimeout(() => setSuccess(null), 3000);
    } catch (err) {
      const message = err instanceof Error ? err.message : 'Failed to create employee';
      setError(message);
      if (message.includes('expired')) {
        localStorage.removeItem('sessionId');
        navigate('/');
      }
    }
  };

  const handleEditSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!sessionId || editingId === null) return;

    try {
      setError(null);
      const updated = await employeeApi.updateEmployee(editingId, editFormData, sessionId);
      setEmployees(employees.map((emp) => (emp.id === editingId ? updated : emp)));
      setSuccess('Employee updated successfully');
      setShowEditModal(false);
      setEditingId(null);
      setTimeout(() => setSuccess(null), 3000);
    } catch (err) {
      const message = err instanceof Error ? err.message : 'Failed to update employee';
      setError(message);
      if (message.includes('expired')) {
        localStorage.removeItem('sessionId');
        navigate('/');
      }
    }
  };

  const handleEditClick = (employee: Employee) => {
    setEditingId(employee.id);
    setEditFormData({
      name: employee.name,
      email: employee.email,
      isActive: employee.isActive,
    });
    setShowEditModal(true);
  };

  const toggleActive = async (employee: Employee) => {
    if (!sessionId) return;

    try {
      setError(null);
      const updated = await employeeApi.updateEmployee(
        employee.id,
        { isActive: !employee.isActive },
        sessionId
      );
      setEmployees(employees.map((emp) => (emp.id === employee.id ? updated : emp)));
      setSuccess(
        updated.isActive ? `${employee.name} activated` : `${employee.name} deactivated`
      );
      setTimeout(() => setSuccess(null), 3000);
    } catch (err) {
      const message = err instanceof Error ? err.message : 'Failed to update employee';
      setError(message);
      if (message.includes('expired')) {
        localStorage.removeItem('sessionId');
        navigate('/');
      }
    }
  };

  const handleLogout = () => {
    localStorage.removeItem('sessionId');
    localStorage.removeItem('expiresAt');
    localStorage.removeItem('username');
    navigate('/');
  };

  if (loading && employees.length === 0) {
    return (
      <div className="employee-container">
        <nav className="navbar">
          <div className="navbar-content">
            <h1 className="navbar-title">🌾 Farm Management</h1>
            <div className="nav-buttons">
              <button onClick={() => navigate('/dashboard')} className="nav-link">
                Dashboard
              </button>
              <button onClick={handleLogout} className="logout-button">
                Logout
              </button>
            </div>
          </div>
        </nav>
        <div className="employee-content">
          <p>Loading employees...</p>
        </div>
      </div>
    );
  }

  return (
    <div className="employee-container">
      <nav className="navbar">
        <div className="navbar-content">
          <h1 className="navbar-title">🌾 Farm Management</h1>
          <div className="nav-buttons">
            <button onClick={() => navigate('/dashboard')} className="nav-link">
              Dashboard
            </button>
            <button onClick={handleLogout} className="logout-button">
              Logout
            </button>
          </div>
        </div>
      </nav>

      <div className="employee-content">
        <div className="employee-header">
          <h2>Employee Management</h2>
          <button
            onClick={() => {
              setFormData({ name: '', email: '', role: 'Labor' });
              setShowCreateModal(true);
            }}
            className="btn-primary"
          >
            + Create Employee
          </button>
        </div>

        {error && (
          <div className="alert alert-error">
            <span className="alert-icon">❌</span>
            <span>{error}</span>
            <button className="alert-close" onClick={() => setError(null)}>
              ×
            </button>
          </div>
        )}

        {success && (
          <div className="alert alert-success">
            <span className="alert-icon">✅</span>
            <span>{success}</span>
            <button className="alert-close" onClick={() => setSuccess(null)}>
              ×
            </button>
          </div>
        )}

        {employees.length === 0 ? (
          <div className="empty-state">
            <p>No employees yet. Create one to get started!</p>
          </div>
        ) : (
          <div className="table-container">
            <table className="employees-table">
              <thead>
                <tr>
                  <th>ID</th>
                  <th>Name</th>
                  <th>Email</th>
                  <th>Role</th>
                  <th>Status</th>
                  <th>Created</th>
                  <th>Actions</th>
                </tr>
              </thead>
              <tbody>
                {employees.map((emp) => (
                  <tr key={emp.id}>
                    <td>{emp.id}</td>
                    <td>{emp.name}</td>
                    <td>{emp.email || '-'}</td>
                    <td>
                      <span className={`badge badge-${emp.role.toLowerCase()}`}>
                        {emp.role}
                      </span>
                    </td>
                    <td>
                      <span
                        className={`badge ${emp.isActive ? 'badge-active' : 'badge-inactive'}`}
                      >
                        {emp.isActive ? 'Active' : 'Inactive'}
                      </span>
                    </td>
                    <td>{new Date(emp.createdAt).toLocaleDateString()}</td>
                    <td className="actions">
                      <button
                        onClick={() => handleEditClick(emp)}
                        className="btn-sm btn-secondary"
                        title="Edit employee"
                      >
                        ✏️ Edit
                      </button>
                      <button
                        onClick={() => toggleActive(emp)}
                        className={`btn-sm ${emp.isActive ? 'btn-warning' : 'btn-success'}`}
                        title={emp.isActive ? 'Deactivate employee' : 'Activate employee'}
                      >
                        {emp.isActive ? '🔒 Deactivate' : '🔓 Activate'}
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>

      {/* Create Modal */}
      {showCreateModal && (
        <div className="modal-overlay">
          <div className="modal">
            <div className="modal-header">
              <h3>Create New Employee</h3>
              <button className="btn-close" onClick={() => setShowCreateModal(false)}>
                ×
              </button>
            </div>
            <form onSubmit={handleCreateSubmit} className="modal-body">
              <div className="form-group">
                <label htmlFor="create-name">Name *</label>
                <input
                  id="create-name"
                  type="text"
                  value={formData.name}
                  onChange={(e) => setFormData({ ...formData, name: e.target.value })}
                  placeholder="Employee full name"
                  required
                />
              </div>
              <div className="form-group">
                <label htmlFor="create-email">Email</label>
                <input
                  id="create-email"
                  type="email"
                  value={formData.email || ''}
                  onChange={(e) => setFormData({ ...formData, email: e.target.value })}
                  placeholder="Employee email"
                />
              </div>
              <div className="form-group">
                <label htmlFor="create-role">Role</label>
                <select
                  id="create-role"
                  value={formData.role || 'Labor'}
                  onChange={(e) =>
                    setFormData({
                      ...formData,
                      role: e.target.value as 'Admin' | 'Labor',
                    })
                  }
                >
                  <option value="Labor">Labor</option>
                  <option value="Admin">Admin</option>
                </select>
              </div>
              <div className="modal-footer">
                <button
                  type="button"
                  onClick={() => setShowCreateModal(false)}
                  className="btn-secondary"
                >
                  Cancel
                </button>
                <button type="submit" className="btn-primary">
                  Create
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* Edit Modal */}
      {showEditModal && editingId !== null && (
        <div className="modal-overlay">
          <div className="modal">
            <div className="modal-header">
              <h3>Edit Employee</h3>
              <button className="btn-close" onClick={() => setShowEditModal(false)}>
                ×
              </button>
            </div>
            <form onSubmit={handleEditSubmit} className="modal-body">
              <div className="form-group">
                <label htmlFor="edit-name">Name</label>
                <input
                  id="edit-name"
                  type="text"
                  value={editFormData.name || ''}
                  onChange={(e) => setEditFormData({ ...editFormData, name: e.target.value })}
                  placeholder="Employee full name"
                />
              </div>
              <div className="form-group">
                <label htmlFor="edit-email">Email</label>
                <input
                  id="edit-email"
                  type="email"
                  value={editFormData.email || ''}
                  onChange={(e) => setEditFormData({ ...editFormData, email: e.target.value })}
                  placeholder="Employee email"
                />
              </div>
              <div className="form-group">
                <label htmlFor="edit-active">
                  <input
                    id="edit-active"
                    type="checkbox"
                    checked={editFormData.isActive ?? true}
                    onChange={(e) =>
                      setEditFormData({ ...editFormData, isActive: e.target.checked })
                    }
                  />
                  Employee is Active
                </label>
              </div>
              <div className="modal-footer">
                <button
                  type="button"
                  onClick={() => setShowEditModal(false)}
                  className="btn-secondary"
                >
                  Cancel
                </button>
                <button type="submit" className="btn-primary">
                  Save Changes
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
};

export default EmployeeManagement;
