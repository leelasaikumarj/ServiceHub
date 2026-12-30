import { createContext, useContext } from 'react';
import type { Account, Registration } from './types';

export type RestoreState = 'restoring' | 'failed' | 'ready';

export interface AuthContextValue {
  user: Account | null;
  restoreState: RestoreState;
  retryRestore: () => void;
  login: (email: string, password: string) => Promise<Account>;
  register: (registration: Registration) => Promise<void>;
  logout: () => void;
  createProfessional: () => Promise<void>;
  updateProfile: (type: 'customer' | 'professional', fullName: string, phoneNumber: string) => Promise<void>;
}

export const AuthContext = createContext<AuthContextValue | null>(null);

export function useAuth() {
  const context = useContext(AuthContext);
  if (!context) throw new Error('useAuth must be used within AuthProvider.');
  return context;
}
