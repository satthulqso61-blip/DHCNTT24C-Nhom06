import { createContext, useContext } from 'react';
import type { AuthResponse, UserProfileDto } from '@/types/auth';
import type { LoginPayload, RegisterPayload } from '../api/authApi';

export interface AuthContextValue {
  user: UserProfileDto | null;
  isInitializing: boolean;
  isAuthenticated: boolean;
  login: (payload: LoginPayload) => Promise<AuthResponse>;
  register: (payload: RegisterPayload) => Promise<AuthResponse>;
  logout: () => Promise<void>;
  updateSessionUser: (user: UserProfileDto) => void;
}

export const AuthContext = createContext<AuthContextValue | null>(null);

export function useAuth(): AuthContextValue {
  const context = useContext(AuthContext);
  if (!context) {
    throw new Error('useAuth must be used inside AuthProvider.');
  }
  return context;
}
