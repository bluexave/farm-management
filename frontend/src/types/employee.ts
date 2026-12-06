export interface Employee {
  id: number;
  name: string;
  email?: string;
  role: 'Admin' | 'Labor';
  isActive: boolean;
  createdAt: string;
}

export interface CreateEmployeeRequest {
  name: string;
  email?: string;
  role?: 'Admin' | 'Labor';
}

export interface UpdateEmployeeRequest {
  name?: string;
  email?: string;
  isActive?: boolean;
}
