'use client';
import React, { createContext, useContext, useEffect, useState } from 'react';
import { api, ApiError } from '@/lib/api-client';
import { getCurrentTenantIdentification } from '@/lib/tenant-utils';

interface Tenant {
  id: string;
  name: string;
  identification: string;
}

interface TenantContextValue {
  currentTenant: Tenant | null;
  isLoading: boolean;
  error: string | null;
}

const TenantContext = createContext<TenantContextValue | undefined>(undefined);

export function useTenant() {
  const context = useContext(TenantContext);
  if (!context) throw new Error('useTenant must be used within TenantProvider');
  return context;
}

export function TenantProvider({ children }: { children: React.ReactNode }) {
  const [currentTenant, setCurrentTenant] = useState<Tenant | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  
  useEffect(() => {
    const identification = getCurrentTenantIdentification();
    if (!identification) {
      setIsLoading(false);
      return;
    }
    
    api.get<Tenant>(`/tenants/lookup?identification=${identification}`)
      .then((tenant) => {
        setCurrentTenant(tenant);
        setIsLoading(false);
      })
      .catch((err) => {
        setError(err instanceof ApiError && err.status === 404 
          ? `Tenant "${identification}" not found` 
          : "Failed to resolve tenant");
        setIsLoading(false);
      });
  }, []);
  
  if (error) {
    return (
      <div className="flex h-screen flex-col items-center justify-center bg-gray-50 text-gray-800">
        <h1 className="text-3xl font-bold">Access Denied</h1>
        <p className="text-red-500 mt-2">{error}</p>
      </div>
    );
  }
  
  return (
    <TenantContext.Provider value={{ currentTenant, isLoading, error }}>
      {children}
    </TenantContext.Provider>
  );
}
