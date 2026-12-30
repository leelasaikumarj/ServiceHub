import { apiClient } from '../../services/api';

const storageKey = 'servicehub.session';

export interface StoredSession {
  accessToken: string;
  expiresAt: string;
}

export function saveSession({ accessToken, expiresAt }: StoredSession) {
  sessionStorage.setItem(storageKey, JSON.stringify({ accessToken, expiresAt }));
  apiClient.defaults.headers.common.Authorization = `Bearer ${accessToken}`;
}

export function clearSession() {
  sessionStorage.removeItem(storageKey);
  delete apiClient.defaults.headers.common.Authorization;
}

/** Returns the unexpired stored session and attaches its token to API requests; otherwise clears it. */
export function loadSession(): StoredSession | null {
  try {
    const session = JSON.parse(sessionStorage.getItem(storageKey) ?? 'null') as Partial<StoredSession> | null;
    if (session?.accessToken && session.expiresAt && Date.parse(session.expiresAt) > Date.now()) {
      const restored = { accessToken: session.accessToken, expiresAt: session.expiresAt };
      saveSession(restored);
      return restored;
    }
  } catch {
    // Unreadable stored data is treated as no session.
  }
  clearSession();
  return null;
}
