import { create } from 'zustand';
import { persist } from 'zustand/middleware';
import type { AuthResult, User } from '../types';

interface AuthState {
  user: User | null; accessToken: string | null; refreshToken: string | null;
  setSession: (r: AuthResult) => void; clear: () => void;
}
export const useAuthStore = create<AuthState>()(persist((set) => ({
  user: null, accessToken: null, refreshToken: null,
  setSession: (r) => set({ user: r.user, accessToken: r.accessToken, refreshToken: r.refreshToken }),
  clear: () => set({ user: null, accessToken: null, refreshToken: null }),
}), { name: 'dormhub-auth' }));

// Rotation across tabs: pick up the newest refresh token instead of reusing a spent one.
window.addEventListener('storage', (e) => { if (e.key === 'dormhub-auth') void useAuthStore.persist.rehydrate(); });
