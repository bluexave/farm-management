export type EmployeeStatus = 'Initialized' | 'Ready' | 'Locked';

export interface Employee {
  id: number;
  name: string;
  email: string | null;
  role: 'Admin' | 'Labor';
  status: EmployeeStatus;
  createdAt: string;
}

export interface EmployeeMutationResponse extends Employee {
  enrollmentEmailStatus?: 'Sent' | 'Failed';
}

export interface CreateEmployeeRequest {
  name: string;
  email: string;
  role?: 'Admin' | 'Labor';
  username?: string;
  password?: string;
}

export interface UpdateEmployeeRequest {
  name?: string;
  email?: string;
  status?: EmployeeStatus;
  resetEnrollment?: boolean;
}
