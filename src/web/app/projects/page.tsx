'use client';
import { useEffect, useState } from 'react';
import { useRouter } from 'next/navigation';
import { api } from '@/lib/api-client';
import Link from 'next/link';
import { useAuthStore } from '@/store/auth-store';
import { useTenant } from '@/context/tenant-provider';

interface Project {
  id: string;
  name: string;
  description: string;
  status: number;
}

export default function ProjectsPage() {
  const [projects, setProjects] = useState<Project[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const router = useRouter();

  const initializeAuth = useAuthStore((state) => state.initialize);
  const isPlatformAdmin = useAuthStore((state) => state.isPlatformAdmin);
  const signOut = useAuthStore((state) => state.signOut);
  const { currentTenant } = useTenant();
  
  useEffect(() => {
    initializeAuth();
    
    const token = localStorage.getItem("auth-token");
    if (!token) {
      router.push("/login");
      return;
    }
    
    api.get<Project[]>('/projects')
      .then((data) => {
        setProjects(data);
        setIsLoading(false);
      })
      .catch((err: unknown) => {
        setError(err instanceof Error ? err.message : "Failed to retrieve projects");
        setIsLoading(false);
      });
  }, [router, initializeAuth]);

  const handleSignOut = () => {
    signOut();
    router.push('/login');
  };

  const getStatusBadge = (status: number) => {
    switch (status) {
      case 0:
        return (
          <span className="inline-flex items-center rounded-md bg-emerald-500/10 px-2 py-1 text-xs font-medium text-emerald-400 ring-1 ring-inset ring-emerald-500/20">
            Active
          </span>
        );
      case 1:
        return (
          <span className="inline-flex items-center rounded-md bg-blue-500/10 px-2 py-1 text-xs font-medium text-blue-400 ring-1 ring-inset ring-blue-500/20">
            Completed
          </span>
        );
      case 2:
        return (
          <span className="inline-flex items-center rounded-md bg-zinc-500/10 px-2 py-1 text-xs font-medium text-zinc-400 ring-1 ring-inset ring-zinc-500/20">
            Archived
          </span>
        );
      default:
        return (
          <span className="inline-flex items-center rounded-md bg-zinc-500/10 px-2 py-1 text-xs font-medium text-zinc-400 ring-1 ring-inset ring-zinc-500/20">
            Unknown
          </span>
        );
    }
  };
  
  if (isLoading && !error) {
    return (
      <div className="min-h-screen bg-zinc-950 flex items-center justify-center text-zinc-400">
        <div className="flex flex-col items-center space-y-2">
          <div className="h-8 w-8 animate-spin rounded-full border-4 border-violet-500 border-t-transparent" />
          <p className="text-sm">Loading dashboard...</p>
        </div>
      </div>
    );
  }
  
  return (
    <div className="min-h-screen bg-zinc-950 text-zinc-50 flex flex-col">
      {/* Top Header Panel */}
      <header className="w-full border-b border-zinc-800/60 bg-zinc-900/20 backdrop-blur-md sticky top-0 z-50">
        <div className="mx-auto max-w-4xl px-8 h-16 flex items-center justify-between">
          <div className="flex items-center space-x-3">
            <div className="h-8 w-8 rounded-lg bg-gradient-to-tr from-violet-600 to-indigo-600 flex items-center justify-center font-bold text-white shadow-md shadow-violet-950/30">
              P
            </div>
            <div>
              <span className="block text-[10px] text-zinc-500 uppercase tracking-wider font-semibold">Active Tenant</span>
              <span className="text-sm font-semibold text-zinc-200">
                {currentTenant?.name || "Loading..."}
              </span>
            </div>
          </div>
          
          <div className="flex items-center space-x-4">
            {isPlatformAdmin && (
              <Link
                href="/platform/admins"
                className="text-xs font-semibold text-zinc-300 hover:text-zinc-100 bg-zinc-900 border border-zinc-800/80 px-3.5 py-2 rounded-lg transition-all duration-200 hover:border-zinc-700/80"
              >
                Platform Admin Portal
              </Link>
            )}
            <button
              onClick={handleSignOut}
              className="text-xs font-semibold text-red-400 hover:text-red-300 bg-red-950/10 hover:bg-red-950/20 border border-red-900/30 px-3.5 py-2 rounded-lg transition-all duration-200 hover:border-red-900/60"
            >
              Sign Out
            </button>
          </div>
        </div>
      </header>

      {/* Main Content */}
      <main className="flex-1 p-8">
        <div className="mx-auto max-w-4xl bg-zinc-900/40 backdrop-blur-md border border-zinc-800/80 rounded-2xl p-8 shadow-2xl transition-all duration-300 hover:shadow-violet-950/5">
          <div className="flex justify-between items-center mb-8">
            <div>
              <h1 className="text-3xl font-extrabold tracking-tight bg-gradient-to-r from-white via-zinc-200 to-zinc-400 bg-clip-text text-transparent py-1">
                Projects
              </h1>
              <p className="text-zinc-400 text-sm mt-1">Manage and track your workspace projects</p>
            </div>
            <Link href="/projects/new" className="rounded-lg bg-gradient-to-r from-violet-600 to-indigo-600 hover:from-violet-500 hover:to-indigo-500 px-4 py-2 text-white font-semibold shadow-[0_0_15px_rgba(124,58,237,0.3)] hover:shadow-[0_0_20px_rgba(124,58,237,0.5)] transition-all duration-300 hover:scale-[1.02] active:scale-[0.98]">
              New Project
            </Link>
          </div>
          
          {error && (
            <div className="rounded-lg bg-red-950/30 border border-red-800/50 p-4 text-red-400 text-sm mb-6">
              {error}
            </div>
          )}

          {projects.length === 0 ? (
            <div className="text-center py-12 border border-dashed border-zinc-800 rounded-xl">
              <p className="text-zinc-400">No projects found. Create one to get started!</p>
            </div>
          ) : (
            <ul className="divide-y divide-zinc-800/60">
              {projects.map((p) => (
                <li key={p.id} className="py-4 flex justify-between items-center transition-all duration-300 hover:bg-zinc-800/20 px-4 -mx-4 rounded-lg">
                  <div className="space-y-1">
                    <div className="flex items-center space-x-3">
                      <h3 className="font-semibold text-zinc-100">{p.name}</h3>
                      {getStatusBadge(p.status)}
                    </div>
                    <p className="text-sm text-zinc-400">{p.description || "No description provided."}</p>
                  </div>
                  <Link href={`/projects/${p.id}/edit`} className="text-violet-400 hover:text-violet-300 font-medium hover:underline transition-colors">
                    Edit
                  </Link>
                </li>
              ))}
            </ul>
          )}
        </div>
      </main>
    </div>
  );
}
