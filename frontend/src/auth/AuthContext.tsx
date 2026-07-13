import { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react';
import type { ReactNode } from 'react';
import { setUnauthorizedHandler, tokenStorage } from '../api/client';
import { authApi } from '../api/endpoints';
import type { AuthResponse, LoginRequest, User } from '../api/types';

interface AuthState {
  user: User | null;
  /** True until we've resolved whether an existing token is valid. */
  initializing: boolean;
  login: (credentials: LoginRequest) => Promise<void>;
  logout: () => void;
}

const AuthContext = createContext<AuthState | undefined>(undefined);

const USER_KEY = 'taskflow.user';

function readStoredUser(): User | null {
  const raw = localStorage.getItem(USER_KEY);
  if (!raw) return null;
  try {
    return JSON.parse(raw) as User;
  } catch {
    return null;
  }
}

export function AuthProvider({ children }: { children: ReactNode }) {
  // Seed from localStorage so a refresh doesn't flash the login screen.
  const [user, setUser] = useState<User | null>(() => (tokenStorage.get() ? readStoredUser() : null));
  const [initializing, setInitializing] = useState<boolean>(() => Boolean(tokenStorage.get()));

  const applySession = useCallback((session: AuthResponse) => {
    tokenStorage.set(session.token);
    localStorage.setItem(USER_KEY, JSON.stringify(session.user));
    setUser(session.user);
  }, []);

  const logout = useCallback(() => {
    tokenStorage.clear();
    localStorage.removeItem(USER_KEY);
    setUser(null);
  }, []);

  const login = useCallback(
    async (credentials: LoginRequest) => {
      const session = await authApi.login(credentials);
      applySession(session);
    },
    [applySession],
  );

  // A 401 anywhere clears the session; components observing `user` redirect to /login.
  useEffect(() => {
    setUnauthorizedHandler(logout);
  }, [logout]);

  // If we have a token, confirm it's still valid (and refresh the cached user) on startup.
  useEffect(() => {
    if (!tokenStorage.get()) {
      setInitializing(false);
      return;
    }
    let active = true;
    authApi
      .me()
      .then((me) => {
        if (active) setUser(me);
      })
      .catch(() => {
        // 401 handler already cleared the session.
      })
      .finally(() => {
        if (active) setInitializing(false);
      });
    return () => {
      active = false;
    };
  }, []);

  const value = useMemo<AuthState>(
    () => ({ user, initializing, login, logout }),
    [user, initializing, login, logout],
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

// eslint-disable-next-line react-refresh/only-export-components
export function useAuth(): AuthState {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error('useAuth must be used within an AuthProvider');
  return ctx;
}
