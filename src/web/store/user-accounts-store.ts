import { create } from 'zustand';
import { usersApi, UserAccount } from '@/lib/api-client';

interface UserAccountsState {
  users: UserAccount[];
  isLoading: boolean;
  error: string | null;
  fetchUsers: () => Promise<void>;
  clearError: () => void;
}

export const useUserAccountsStore = create<UserAccountsState>((set) => ({
  users: [],
  isLoading: false,
  error: null,
  clearError: () => set({ error: null }),
  fetchUsers: async () => {
    set({ isLoading: true, error: null });
    try {
      const data = await usersApi.getAll();
      set({ users: data });
    } catch (err: any) {
      set({ error: err.message || 'Failed to fetch users' });
    } finally {
      set({ isLoading: false });
    }
  },
}));
