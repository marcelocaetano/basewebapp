import { create } from 'zustand';

interface User {
  id: string;
  email: string;
  isPlatformAdmin: boolean;
}

interface AuthState {
  currentUser: User | null;
  isPlatformAdmin: boolean;
  initialize: () => void;
  signOut: () => void;
}

function parseJwt(token: string) {
  try {
    const base64Url = token.split('.')[1];
    const base64 = base64Url.replace(/-/g, '+').replace(/_/g, '/');
    const jsonPayload = decodeURIComponent(
      atob(base64)
        .split('')
        .map((c) => '%' + ('00' + c.charCodeAt(0).toString(16)).slice(-2))
        .join('')
    );
    return JSON.parse(jsonPayload);
  } catch {
    return null;
  }
}

export const useAuthStore = create<AuthState>((set) => ({
  currentUser: null,
  isPlatformAdmin: false,
  initialize: () => {
    if (typeof window === 'undefined') return;
    const token = localStorage.getItem('auth-token');
    if (token) {
      const claims = parseJwt(token);
      if (claims) {
        const isAdm = claims.isPlatformAdmin === "true" || claims.isPlatformAdmin === true;
        set({
          currentUser: {
            id: claims.sub || claims.nameid || '',
            email: claims.email || '',
            isPlatformAdmin: isAdm
          },
          isPlatformAdmin: isAdm
        });
      }
    }
  },
  signOut: () => {
    localStorage.removeItem('auth-token');
    localStorage.removeItem('refresh-token');
    set({ currentUser: null, isPlatformAdmin: false });
  }
}));
