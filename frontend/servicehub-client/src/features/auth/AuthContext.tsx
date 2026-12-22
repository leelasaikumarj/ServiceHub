import { useCallback, useEffect, useMemo, useState } from 'react';
import type { ReactNode } from 'react';
import { apiClient } from '../../services/api';
import type { Account, TokenResponse } from './types';
import { AuthContext } from './authState';
import type { AuthContextValue } from './authState';

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<Account | null>(null);
  const [expiresAt, setExpiresAt] = useState<string | null>(null);

  const logout = useCallback(() => {
    delete apiClient.defaults.headers.common.Authorization;
    setUser(null);
    setExpiresAt(null);
  }, []);

  const applySession = useCallback((session: TokenResponse) => {
    apiClient.defaults.headers.common.Authorization = `Bearer ${session.accessToken}`;
    setUser(session.user);
    setExpiresAt(session.expiresAt);
  }, []);

  useEffect(() => {
    if (!expiresAt) return;
    const timer = window.setTimeout(logout, Math.max(0, new Date(expiresAt).getTime() - Date.now()));
    return () => window.clearTimeout(timer);
  }, [expiresAt, logout]);

  useEffect(() => {
    const interceptor = apiClient.interceptors.response.use(undefined, (error: unknown) => {
      if (typeof error === 'object' && error !== null && 'response' in error &&
        typeof error.response === 'object' && error.response !== null &&
        'status' in error.response && error.response.status === 401 &&
        apiClient.defaults.headers.common.Authorization) {
        logout();
      }
      return Promise.reject(error);
    });
    return () => apiClient.interceptors.response.eject(interceptor);
  }, [logout]);

  const value = useMemo<AuthContextValue>(() => ({
    user,
    login: async (email, password) => {
      const { data } = await apiClient.post<TokenResponse>('/api/v1/auth/login', { email, password });
      applySession(data);
      return data.user;
    },
    register: async (registration) => {
      await apiClient.post('/api/v1/auth/register', registration);
    },
    logout,
    createProfessional: async () => {
      const { data } = await apiClient.post<TokenResponse>('/api/v1/profiles/professional');
      applySession(data);
    },
    updateProfile: async (type, fullName, phoneNumber) => {
      const { data } = await apiClient.put<Account>(`/api/v1/profiles/${type}`, { fullName, phoneNumber });
      setUser(data);
    },
  }), [user, applySession, logout]);

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}
