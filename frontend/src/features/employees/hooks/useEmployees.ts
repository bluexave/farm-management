import { useCallback, useEffect, useRef, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { employeeApi } from '../../../services/employee';
import { CreateEmployeeRequest, Employee, EmployeeMutationResponse, UpdateEmployeeRequest } from '../../../types/employee';

const employeeFromResponse = ({ enrollmentEmailStatus, ...employee }: EmployeeMutationResponse): Employee => employee;

export const useEmployees = () => {
  const navigate = useNavigate();
  const sessionId = localStorage.getItem('sessionId');
  const [employees, setEmployees] = useState<Employee[]>([]);
  const [loading, setLoading] = useState(true);
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const successTimer = useRef<ReturnType<typeof setTimeout> | null>(null);
  const mounted = useRef(true);

  const dismissSuccess = useCallback(() => {
    if (successTimer.current !== null) {
      clearTimeout(successTimer.current);
      successTimer.current = null;
    }
    setSuccess(null);
  }, []);

  const showSuccess = useCallback((message: string) => {
    if (!mounted.current) return;
    dismissSuccess();
    setSuccess(message);
    successTimer.current = setTimeout(() => {
      setSuccess(null);
      successTimer.current = null;
    }, 3000);
  }, [dismissSuccess]);

  useEffect(() => {
    mounted.current = true;
    return () => {
      mounted.current = false;
      if (successTimer.current !== null) clearTimeout(successTimer.current);
    };
  }, []);

  const reportError = useCallback((err: unknown, fallback: string) => {
    const message = err instanceof Error ? err.message : fallback;
    setError(message);
    if (message.includes('expired')) {
      localStorage.removeItem('sessionId');
      navigate('/');
    }
  }, [navigate]);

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
    if (!sessionId) {
      navigate('/');
      return;
    }

    const loadEmployees = async () => {
      try {
        setLoading(true);
        setError(null);
        setEmployees(await employeeApi.listEmployees(sessionId));
      } catch (err) {
        reportError(err, 'Failed to load employees');
      } finally {
        setLoading(false);
      }
    };
    loadEmployees();
  }, [sessionId, navigate, reportError]);

  const createEmployee = async (data: CreateEmployeeRequest): Promise<boolean> => {
    if (!sessionId) return false;
    try {
      setError(null);
      setSubmitting(true);
      const result = await employeeApi.createEmployee(data, sessionId);
      setEmployees(current => [...current, employeeFromResponse(result)]);
      reportDelivery(result, 'Employee created.');
      return true;
    } catch (err) {
      reportError(err, 'Failed to create employee');
      return false;
    } finally {
      setSubmitting(false);
    }
  };

  const editEmployee = async (id: number, data: UpdateEmployeeRequest): Promise<boolean> => {
    if (!sessionId) return false;
    try {
      setError(null);
      setSubmitting(true);
      const result = await employeeApi.updateEmployee(id, data, sessionId);
      setEmployees(current => current.map(employee => employee.id === id ? employeeFromResponse(result) : employee));
      showSuccess('Employee updated successfully');
      return true;
    } catch (err) {
      reportError(err, 'Failed to update employee');
      return false;
    } finally {
      setSubmitting(false);
    }
  };

  const updateEmployeeAction = async (employee: Employee, updates: UpdateEmployeeRequest) => {
    if (!sessionId) return;
    if (updates.resetEnrollment && !window.confirm('This will revoke all registered devices and email a new enrollment code. Continue?')) return;
    try {
      setError(null);
      setSubmitting(true);
      const result = await employeeApi.updateEmployee(employee.id, updates, sessionId);
      setEmployees(current => current.map(item => item.id === employee.id ? employeeFromResponse(result) : item));
      reportDelivery(result, updates.resetEnrollment ? 'Enrollment restarted.' : `${employee.name} updated.`);
    } catch (err) {
      reportError(err, 'Failed to update employee');
    } finally {
      setSubmitting(false);
    }
  };

  return {
    employees, loading, submitting, error, success,
    dismissError: () => setError(null), dismissSuccess,
    createEmployee, editEmployee, updateEmployeeAction,
  };
};
