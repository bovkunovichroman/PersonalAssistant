import { create } from 'zustand';
import { setAuthToken } from '@/api/client';

const TOKEN_KEY = 'planner.token';
const EXPIRY_KEY = 'planner.token.expiresAt';

function readStoredToken(): { token: string | null; expiresAt: string | null } {
  try {
    const token = localStorage.getItem(TOKEN_KEY);
    const expiresAt = localStorage.getItem(EXPIRY_KEY);

    if (token && expiresAt && new Date(expiresAt).getTime() < Date.now()) {
      localStorage.removeItem(TOKEN_KEY);
      localStorage.removeItem(EXPIRY_KEY);
      return { token: null, expiresAt: null };
    }

    return { token, expiresAt };
  } catch {
    return { token: null, expiresAt: null };
  }
}

interface AuthState {
  token: string | null;
  expiresAt: string | null;
  /** Session is alive but the screen is locked after inactivity: only the PIN is needed. */
  isLocked: boolean;
  signIn: (token: string, expiresAt: string) => void;
  signOut: () => void;
  lock: () => void;
  unlock: () => void;
}

const initial = readStoredToken();
setAuthToken(initial.token);

export const useAuthStore = create<AuthState>((set) => ({
  token: initial.token,
  expiresAt: initial.expiresAt,
  isLocked: false,

  signIn: (token, expiresAt) => {
    try {
      localStorage.setItem(TOKEN_KEY, token);
      localStorage.setItem(EXPIRY_KEY, expiresAt);
    } catch {
      // Private mode / storage disabled: the session simply will not survive a reload.
    }
    setAuthToken(token);
    set({ token, expiresAt, isLocked: false });
  },

  signOut: () => {
    try {
      localStorage.removeItem(TOKEN_KEY);
      localStorage.removeItem(EXPIRY_KEY);
    } catch {
      // ignored
    }
    setAuthToken(null);
    set({ token: null, expiresAt: null, isLocked: false });
  },

  lock: () => set({ isLocked: true }),

  unlock: () => set({ isLocked: false }),
}));
