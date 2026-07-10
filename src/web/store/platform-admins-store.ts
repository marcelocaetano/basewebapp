import { create } from 'zustand';
import {
  platformAdminsApi,
  PlatformAdmin,
  PlatformAdminMembership,
} from '@/lib/api-client';

interface PlatformAdminsState {
  admins: PlatformAdmin[];
  memberships: PlatformAdminMembership[];
  isLoading: boolean;
  error: string | null;
  fetchAdmins: () => Promise<void>;
  fetchMemberships: (id: string) => Promise<void>;
  grant: (userId: string, notes?: string | null) => Promise<void>;
  revoke: (id: string) => Promise<void>;
  addMembership: (id: string, tenantId: string, role: string) => Promise<void>;
  removeMembership: (id: string, membershipId: string) => Promise<void>;
  clearError: () => void;
}

export const usePlatformAdminsStore = create<PlatformAdminsState>((set) => ({
  admins: [],
  memberships: [],
  isLoading: false,
  error: null,
  clearError: () => set({ error: null }),
  fetchAdmins: async () => {
    set({ isLoading: true, error: null });
    try {
      const data = await platformAdminsApi.getAll();
      set({ admins: data });
    } catch (err: any) {
      set({ error: err.message || 'Failed to fetch platform admins' });
    } finally {
      set({ isLoading: false });
    }
  },
  fetchMemberships: async (id: string) => {
    set({ isLoading: true, error: null });
    try {
      const data = await platformAdminsApi.getMemberships(id);
      set({ memberships: data });
    } catch (err: any) {
      set({ error: err.message || 'Failed to fetch memberships' });
    } finally {
      set({ isLoading: false });
    }
  },
  grant: async (userId: string, notes?: string | null) => {
    set({ isLoading: true, error: null });
    try {
      await platformAdminsApi.grant({ userId, notes });
      // Refresh the list of admins
      const data = await platformAdminsApi.getAll();
      set({ admins: data });
    } catch (err: any) {
      set({ error: err.message || 'Failed to grant platform admin access' });
      throw err;
    } finally {
      set({ isLoading: false });
    }
  },
  revoke: async (id: string) => {
    set({ isLoading: true, error: null });
    try {
      await platformAdminsApi.revoke(id);
      // Refresh the list of admins
      const data = await platformAdminsApi.getAll();
      set({ admins: data });
    } catch (err: any) {
      set({ error: err.message || 'Failed to revoke platform admin access' });
      throw err;
    } finally {
      set({ isLoading: false });
    }
  },
  addMembership: async (id: string, tenantId: string, role: string) => {
    set({ isLoading: true, error: null });
    try {
      await platformAdminsApi.addMembership(id, { tenantId, role });
      // Refresh memberships
      const data = await platformAdminsApi.getMemberships(id);
      set({ memberships: data });
    } catch (err: any) {
      set({ error: err.message || 'Failed to add membership' });
      throw err;
    } finally {
      set({ isLoading: false });
    }
  },
  removeMembership: async (id: string, membershipId: string) => {
    set({ isLoading: true, error: null });
    try {
      await platformAdminsApi.removeMembership(id, membershipId);
      // Refresh memberships
      const data = await platformAdminsApi.getMemberships(id);
      set({ memberships: data });
    } catch (err: any) {
      set({ error: err.message || 'Failed to remove membership' });
      throw err;
    } finally {
      set({ isLoading: false });
    }
  },
}));
