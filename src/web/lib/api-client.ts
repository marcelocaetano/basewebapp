const API_URL = typeof window !== 'undefined'
  ? `http://${window.location.hostname}:5226/api/v1`
  : "http://localhost:5226/api/v1";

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
    throw new ApiError(response.status, errText || response.statusText);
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
