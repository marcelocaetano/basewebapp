import { create } from 'zustand';
import { tenantsApi, Tenant } from '@/lib/api-client';

interface TenantsState {
  tenants: Tenant[];
  isLoading: boolean;
  error: string | null;
  fetchTenants: () => Promise<void>;
  clearError: () => void;
}

export const useTenantsStore = create<TenantsState>((set) => ({
  tenants: [],
  isLoading: false,
  error: null,
  clearError: () => set({ error: null }),
  fetchTenants: async () => {
    set({ isLoading: true, error: null });
    try {
      const data = await tenantsApi.getAll();
      set({ tenants: data });
    } catch (err: any) {
      set({ error: err.message || 'Failed to fetch tenants' });
    } finally {
      set({ isLoading: false });
    }
  },
}));
