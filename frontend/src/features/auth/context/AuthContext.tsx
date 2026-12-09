import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react';
import { tokenStore } from '@/lib/tokenStore';
import type { AuthResponse, UserProfileDto } from '@/types/auth';
import { authApi, type LoginPayload, type RegisterPayload } from '../api/authApi';
import { AuthContext, type AuthContextValue } from './useAuth';

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<UserProfileDto | null>(null);
  const [isInitializing, setIsInitializing] = useState<boolean>(true);

  useEffect(() => {
    const unsubscribe = tokenStore.subscribeSessionCleared(() => {
      setUser(null);
    });
    return unsubscribe;
  }, []);

  useEffect(() => {
    let isMounted = true;

    async function bootstrapSession() {
      try {
        const data = await authApi.refresh();
        if (!isMounted) return;
        tokenStore.setAccessToken(data.accessToken);
        setUser(data.user);
      } catch {
        if (!isMounted) return;
        tokenStore.setAccessToken(null);
        setUser(null);
      } finally {
        if (isMounted) {
          setIsInitializing(false);
        }
      }
    }

    void bootstrapSession();
    return () => {
      isMounted = false;
    };
  }, []);

  const applyAuthResponse = useCallback((data: AuthResponse) => {
    tokenStore.setAccessToken(data.accessToken);
    setUser(data.user);
    return data;
  }, []);

  const login = useCallback(
    async (payload: LoginPayload) => {
      const data = await authApi.login(payload);
      return applyAuthResponse(data);
    },
    [applyAuthResponse],
  );

  const register = useCallback(
    async (payload: RegisterPayload) => {
      const data = await authApi.register(payload);
      return applyAuthResponse(data);
    },
    [applyAuthResponse],
  );

  const logout = useCallback(async () => {
    try {
      await authApi.logout();
    } finally {
      tokenStore.notifySessionCleared();
      setUser(null);
    }
  }, []);

  const updateSessionUser = useCallback((nextUser: UserProfileDto) => {
    setUser(nextUser);
  }, []);

  const value = useMemo<AuthContextValue>(
    () => ({
      user,
      isInitializing,
      isAuthenticated: Boolean(user),
      login,
      register,
      logout,
      updateSessionUser,
    }),
    [user, isInitializing, login, register, logout, updateSessionUser],
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}
