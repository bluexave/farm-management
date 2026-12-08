import React, { useState } from 'react';
import { Navbar } from '../../components/layout/Navbar';
import { AlertBanner } from '../../components/ui/AlertBanner';
import { Employee } from '../../types/employee';
import { CreateEmployeeModal } from './components/CreateEmployeeModal';
import { EditEmployeeModal } from './components/EditEmployeeModal';
import { EmployeeList } from './components/EmployeeList';
import { BlockedDevices } from './components/BlockedDevices';
import { useEmployees } from './hooks/useEmployees';
import './EmployeeManagement.css';

export const EmployeeManagement: React.FC = () => {
  const {
    employees, loading, submitting, error, success, dismissError, dismissSuccess,
    createEmployee, editEmployee, updateEmployeeAction,
  } = useEmployees();
  const [showCreateModal, setShowCreateModal] = useState(false);
  const [editingEmployee, setEditingEmployee] = useState<Employee | null>(null);

  return (
    <div className="employee-container">
      <Navbar destination="/dashboard" destinationLabel="Dashboard" />
      <div className="employee-content">
        {loading && employees.length === 0 ? <p>Loading employees...</p> : (
          <>
            <div className="employee-header">
              <h2>Employee Management</h2>
              <button onClick={() => setShowCreateModal(true)} className="btn-primary">+ Create Employee</button>
            </div>
            {error && <AlertBanner type="error" message={error} onDismiss={dismissError} />}
            {success && <AlertBanner type="success" message={success} onDismiss={dismissSuccess} />}
            <EmployeeList employees={employees} submitting={submitting} onEdit={setEditingEmployee} onUpdate={updateEmployeeAction} />
            <BlockedDevices />
          </>
        )}
      </div>
      {showCreateModal && (
        <CreateEmployeeModal error={error} submitting={submitting} onClose={() => setShowCreateModal(false)} onSubmit={createEmployee} />
      )}
      {editingEmployee && (
        <EditEmployeeModal employee={editingEmployee} error={error} submitting={submitting} onClose={() => setEditingEmployee(null)} onSubmit={editEmployee} />
      )}
    </div>
  );
};

export default EmployeeManagement;
