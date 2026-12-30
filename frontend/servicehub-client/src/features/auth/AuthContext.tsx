import { useCallback, useEffect, useMemo, useState } from 'react';
import type { ReactNode } from 'react';
import { isAxiosError } from 'axios';
import { apiClient } from '../../services/api';
import type { Account, TokenResponse } from './types';
import { AuthContext } from './authState';
import type { AuthContextValue, RestoreState } from './authState';
import { clearSession, loadSession, saveSession } from './sessionStore';

export function AuthProvider({ children }: { children: ReactNode }) {
  const [storedSession] = useState(loadSession);
  const [user, setUser] = useState<Account | null>(null);
  const [expiresAt, setExpiresAt] = useState(storedSession?.expiresAt ?? null);
  const [restoreState, setRestoreState] = useState<RestoreState>(storedSession ? 'restoring' : 'ready');
  const [restoreAttempt, setRestoreAttempt] = useState(0);

  const logout = useCallback(() => {
    clearSession();
    setUser(null);
    setExpiresAt(null);
    setRestoreState('ready');
  }, []);

  const applySession = useCallback((session: TokenResponse) => {
    saveSession(session);
    setUser(session.user);
    setExpiresAt(session.expiresAt);
    setRestoreState('ready');
  }, []);

  useEffect(() => {
    if (!storedSession) return;
    const controller = new AbortController();
    const authorization = `Bearer ${storedSession.accessToken}`;
    // A login or logout made while this request was in flight takes precedence.
    const superseded = () => controller.signal.aborted ||
      apiClient.defaults.headers.common.Authorization !== authorization;
    apiClient.get<Account>('/api/v1/auth/me', { signal: controller.signal })
      .then(({ data }) => {
        if (superseded()) return;
        setUser(data);
        setRestoreState('ready');
      })
      .catch((error: unknown) => {
        if (superseded()) return;
        const status = isAxiosError(error) ? error.response?.status : undefined;
        if (status === 401 || status === 403) logout();
        else setRestoreState('failed');
      });
    return () => controller.abort();
  }, [storedSession, restoreAttempt, logout]);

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
    restoreState,
    retryRestore: () => {
      setRestoreState('restoring');
      setRestoreAttempt((attempt) => attempt + 1);
    },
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
  }), [user, restoreState, applySession, logout]);

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}
