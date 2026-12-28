import axios, { AxiosInstance } from 'axios';
import { API_BASE_URL } from './configuration';

export interface AdminLoginResponse {
  sessionId: string;
  expiresAt: string;
  absoluteExpiresAt: string;
}

export interface ApiError extends Error {
  message: string;
  status: number;
}

class AuthApi {
  private client: AxiosInstance;

  constructor() {
    this.client = axios.create({
      baseURL: API_BASE_URL,
      headers: {
        'Content-Type': 'application/json',
      },
    });
  }

  async login(username: string, password: string): Promise<AdminLoginResponse> {
    try {
      const response = await this.client.post('/auth/admin/login', {
        username,
        password,
      });
      return response.data;
    } catch (error) {
      if (axios.isAxiosError(error)) {
        if (error.response?.status === 401) {
          const err = new Error('Invalid username or password') as ApiError;
          err.status = 401;
          throw err;
        }
        const err = new Error(error.response?.data?.message || 'Login failed') as ApiError;
        err.status = error.response?.status || 500;
        throw err;
      }
      const err = new Error('Network error. Make sure the backend is running.') as ApiError;
      err.status = 0;
      throw err;
    }
  }

  async logout(sessionId: string): Promise<void> {
    await this.client.post('/auth/admin/logout', null, {
      headers: { 'X-Session-Id': sessionId },
    });
  }
}

export const authApi = new AuthApi();
