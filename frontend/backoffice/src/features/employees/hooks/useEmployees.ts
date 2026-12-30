import { useCallback, useEffect, useState } from 'react';
import { useRequiredSession } from '../../../hooks/useRequiredSession';
import { employeeApi, SessionExpiredError } from '../../../services/employee';
import { clearSession, getSessionId } from '../../../services/session';
import { CreateEmployeeRequest, Employee, EmployeeMutationResponse, UpdateEmployeeRequest } from '../../../types/employee';

const employeeFromResponse = ({ enrollmentEmailStatus, ...employee }: EmployeeMutationResponse): Employee => employee;

export const useEmployees = () => {
  const { sessionId } = useRequiredSession();
  const [employees, setEmployees] = useState<Employee[]>([]);
  const [loading, setLoading] = useState(true);
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<{ message: string } | null>(null);

  const dismissSuccess = useCallback(() => {
    setSuccess(null);
  }, []);

  const showSuccess = useCallback((message: string) => {
    setSuccess({ message });
  }, []);

  useEffect(() => {
    if (!success) return;
    const timer = setTimeout(() => setSuccess(null), 3000);
    return () => clearTimeout(timer);
  }, [success]);

  const reportError = useCallback((err: unknown, fallback: string) => {
    const message = err instanceof Error ? err.message : fallback;
    setError(message);
    if (err instanceof SessionExpiredError) {
      if (sessionId) clearSession(sessionId);
    }
  }, [sessionId]);

  const reportDelivery = (result: EmployeeMutationResponse, completedMessage: string) => {
    if (result.enrollmentEmailStatus === 'Failed') {
      dismissSuccess();
      setError(`${completedMessage} Enrollment email failed; restart enrollment to retry.`);
    } else {
      showSuccess(result.enrollmentEmailStatus === 'Sent'
        ? `${completedMessage} Enrollment email accepted for delivery.`
        : completedMessage);
    }
  };

  useEffect(() => {
    if (!sessionId) return;
    let active = true;
    setEmployees([]);
    setSubmitting(false);
    setSuccess(null);

    const loadEmployees = async () => {
      try {
        setLoading(true);
        setError(null);
        const result = await employeeApi.listEmployees(sessionId);
        if (active && getSessionId() === sessionId) setEmployees(result);
      } catch (err) {
        if (active && getSessionId() === sessionId) reportError(err, 'Failed to load employees');
      } finally {
        if (active && getSessionId() === sessionId) setLoading(false);
      }
    };
    void loadEmployees();
    return () => { active = false; };
  }, [sessionId, reportError]);

  const createEmployee = async (data: CreateEmployeeRequest): Promise<boolean> => {
    if (!sessionId) return false;
    try {
      setError(null);
      setSubmitting(true);
      const result = await employeeApi.createEmployee(data, sessionId);
      if (getSessionId() !== sessionId) return false;
      setEmployees(current => [...current, employeeFromResponse(result)]);
      reportDelivery(result, 'Employee created.');
      return true;
    } catch (err) {
      if (getSessionId() === sessionId) reportError(err, 'Failed to create employee');
      return false;
    } finally {
      if (getSessionId() === sessionId) setSubmitting(false);
    }
  };

  const editEmployee = async (id: number, data: UpdateEmployeeRequest): Promise<boolean> => {
    if (!sessionId) return false;
    try {
      setError(null);
      setSubmitting(true);
      const result = await employeeApi.updateEmployee(id, data, sessionId);
      if (getSessionId() !== sessionId) return false;
      setEmployees(current => current.map(employee => employee.id === id ? employeeFromResponse(result) : employee));
      showSuccess('Employee updated successfully');
      return true;
    } catch (err) {
      if (getSessionId() === sessionId) reportError(err, 'Failed to update employee');
      return false;
    } finally {
      if (getSessionId() === sessionId) setSubmitting(false);
    }
  };

  const updateEmployeeAction = async (employee: Employee, updates: UpdateEmployeeRequest) => {
    if (!sessionId) return;
    if (updates.resetEnrollment && !window.confirm('This will revoke all registered devices and email a new enrollment code. Continue?')) return;
    try {
      setError(null);
      setSubmitting(true);
      const result = await employeeApi.updateEmployee(employee.id, updates, sessionId);
      if (getSessionId() !== sessionId) return;
      setEmployees(current => current.map(item => item.id === employee.id ? employeeFromResponse(result) : item));
      reportDelivery(result, updates.resetEnrollment ? 'Enrollment restarted.' : `${employee.name} updated.`);
    } catch (err) {
      if (getSessionId() === sessionId) reportError(err, 'Failed to update employee');
    } finally {
      if (getSessionId() === sessionId) setSubmitting(false);
    }
  };

  return {
    employees, loading, submitting, error, success: success?.message ?? null,
    dismissError: () => setError(null), dismissSuccess,
    createEmployee, editEmployee, updateEmployeeAction,
  };
};
