import axios, { AxiosInstance } from 'axios';
import { Employee, EmployeeMutationResponse, CreateEmployeeRequest, UpdateEmployeeRequest } from '../types/employee';
import { API_BASE_URL } from './configuration';

export class SessionExpiredError extends Error {
  constructor() {
    super('Session expired, please login again');
  }
}

class EmployeeApi {
  private client: AxiosInstance;

  constructor() {
    this.client = axios.create({
      baseURL: API_BASE_URL,
      headers: {
        'Content-Type': 'application/json',
      },
    });
  }

  async createEmployee(
    employee: CreateEmployeeRequest,
    sessionId: string
  ): Promise<EmployeeMutationResponse> {
    try {
      const response = await this.client.post('/employees', employee, {
        headers: {
          'X-Session-Id': sessionId,
        },
      });
      return response.data;
    } catch (error) {
      if (axios.isAxiosError(error)) {
        if (error.response?.status === 401) {
          throw new SessionExpiredError();
        }
        if (error.response?.status === 400) {
          const errors = error.response?.data?.errors || {};
          const message = Object.values(errors).flat().join(', ') || 'Validation error';
          throw new Error(message);
        }
        throw new Error(error.response?.data?.detail || 'Failed to create employee');
      }
      throw new Error('Network error. Make sure the backend is running.');
    }
  }

  async updateEmployee(
    id: number,
    updates: UpdateEmployeeRequest,
    sessionId: string
  ): Promise<EmployeeMutationResponse> {
    try {
      const response = await this.client.put(`/employees/${id}`, updates, {
        headers: {
          'X-Session-Id': sessionId,
        },
      });
      return response.data;
    } catch (error) {
      if (axios.isAxiosError(error)) {
        if (error.response?.status === 401) {
          throw new SessionExpiredError();
        }
        if (error.response?.status === 404) {
          throw new Error('Employee not found');
        }
        if (error.response?.status === 400) {
          const errors = error.response?.data?.errors || {};
          const message = Object.values(errors).flat().join(', ') || 'Validation error';
          throw new Error(message);
        }
        throw new Error(error.response?.data?.detail || 'Failed to update employee');
      }
      throw new Error('Network error. Make sure the backend is running.');
    }
  }

  async getEmployee(id: number, sessionId: string): Promise<Employee> {
    try {
      const response = await this.client.get(`/employees/${id}`, {
        headers: {
          'X-Session-Id': sessionId,
        },
      });
      return response.data;
    } catch (error) {
      if (axios.isAxiosError(error)) {
        if (error.response?.status === 401) {
          throw new SessionExpiredError();
        }
        if (error.response?.status === 404) {
          throw new Error('Employee not found');
        }
        throw new Error(error.response?.data?.detail || 'Failed to get employee');
      }
      throw new Error('Network error. Make sure the backend is running.');
    }
  }

  async listEmployees(sessionId: string): Promise<Employee[]> {
    try {
      const response = await this.client.get('/employees', {
        headers: {
          'X-Session-Id': sessionId,
        },
      });
      return response.data;
    } catch (error) {
      if (axios.isAxiosError(error)) {
        if (error.response?.status === 401) {
          throw new SessionExpiredError();
        }
        throw new Error(error.response?.data?.detail || 'Failed to list employees');
      }
      throw new Error('Network error. Make sure the backend is running.');
    }
  }
}

export const employeeApi = new EmployeeApi();
