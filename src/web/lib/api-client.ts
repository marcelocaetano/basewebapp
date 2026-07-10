const API_URL = typeof window !== 'undefined'
  ? `http://${window.location.hostname}:5500/api/v1`
  : "http://localhost:5500/api/v1";

export class ApiError extends Error {
  constructor(public status: number, message: string) {
    super(message);
    this.name = "ApiError";
  }
}

async function request<T>(path: string, options: RequestInit = {}): Promise<T> {
  const headers = new Headers(options.headers);
  if (typeof window !== 'undefined') {
    const token = localStorage.getItem("auth-token");
    if (token) headers.set("Authorization", `Bearer ${token}`);
  }
  headers.set("Content-Type", "application/json");
  
  const response = await fetch(`${API_URL}${path}`, { ...options, headers });
  if (!response.ok) {
    const errText = await response.text();
    let parsedMessage = errText;
    try {
      const json = JSON.parse(errText);
      if (json && typeof json === 'object') {
        if (json.message) {
          parsedMessage = json.message;
        } else if (json.errors && typeof json.errors === 'object') {
          parsedMessage = Object.values(json.errors).flat().join(', ');
        } else if (json.title) {
          parsedMessage = json.title;
        }
      }
    } catch {}
    throw new ApiError(response.status, parsedMessage || response.statusText);
  }
  if (response.status === 204) return null as any;
  return response.json();
}

export const api = {
  get: <T>(path: string) => request<T>(path),
  post: <T>(path: string, body: any) => request<T>(path, { method: "POST", body: JSON.stringify(body) }),
  put: <T>(path: string, body: any) => request<T>(path, { method: "PUT", body: JSON.stringify(body) }),
  delete: <T>(path: string) => request<T>(path, { method: "DELETE" }),
};

export interface PlatformAdmin {
  id: string;
  personId: string;
  status: string;
  createdBy: string;
  createdAt: string;
  revokedBy: string | null;
  revokedAt: string | null;
  notes: string | null;
  firstName: string;
  lastName: string;
  email: string;
}

export interface GrantPlatformAdminRequest {
  userId: string;
  notes?: string | null;
}

export interface PlatformAdminMembership {
  id: string;
  tenantId: string;
  tenantName: string;
  role: string;
  status: string;
  joinedAt: string;
  createdAt: string;
}

export interface AddPlatformAdminMembershipRequest {
  tenantId: string;
  role: string;
}

export interface UserAccount {
  id: string;
  username: string;
  email: string;
  firstName: string;
  lastName: string;
}

export interface Tenant {
  id: string;
  name: string;
  identification: string;
  status: string;
  plan: string;
}

export const platformAdminsApi = {
  getAll: () => api.get<PlatformAdmin[]>("/platform-admins"),
  getMemberships: (id: string) => api.get<PlatformAdminMembership[]>(`/platform-admins/${id}/memberships`),
  addMembership: (id: string, request: AddPlatformAdminMembershipRequest) =>
    api.post<{ message: string }>(`/platform-admins/${id}/memberships`, request),
  removeMembership: (id: string, membershipId: string) =>
    api.delete<void>(`/platform-admins/${id}/memberships/${membershipId}`),
  grant: (request: GrantPlatformAdminRequest) =>
    api.post<{ message: string }>("/platform-admins", request),
  revoke: (id: string) =>
    api.post<{ message: string }>(`/platform-admins/${id}/revoke`, {}),
};

export const usersApi = {
  getAll: () => api.get<UserAccount[]>("/users"),
};

export const tenantsApi = {
  getAll: () => api.get<Tenant[]>("/tenants"),
};

