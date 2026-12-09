import { http } from '@/lib/http';
import type { AuthResponse, Gender } from '@/types/auth';

export interface LoginPayload {
  email: string;
  password: string;
}

export interface RegisterPayload {
  fullName: string;
  email: string;
  password: string;
  phone?: string | null;
  address?: string | null;
  gender?: Gender | null;
  dateOfBirth?: string | null;
}

export const authApi = {
  async login(payload: LoginPayload): Promise<AuthResponse> {
    const response = await http.post<AuthResponse>('/api/auth/login', payload);
    return response.data;
  },

  async register(payload: RegisterPayload): Promise<AuthResponse> {
    const response = await http.post<AuthResponse>('/api/auth/register', payload);
    return response.data;
  },

  async refresh(): Promise<AuthResponse> {
    const response = await http.post<AuthResponse>('/api/auth/refresh', {});
    return response.data;
  },

  async logout(): Promise<void> {
    await http.post('/api/auth/logout', {});
  },
};
