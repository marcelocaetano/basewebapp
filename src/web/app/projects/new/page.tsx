'use client';
import { useForm } from 'react-hook-form';
import { useState } from 'react';
import { useRouter } from 'next/navigation';
import { api } from '@/lib/api-client';
import Link from 'next/link';

export default function NewProjectPage() {
  const { register, handleSubmit } = useForm();
  const [error, setError] = useState<string | null>(null);
  const [isLoading, setIsLoading] = useState(false);
  const router = useRouter();

  const onSubmit = async (data: any) => {
    setIsLoading(true);
    setError(null);
    try {
      await api.post('/projects', data);
      router.push("/projects");
    } catch (err: any) {
      setError(err.message || "Failed to create project");
    } finally {
      setIsLoading(false);
    }
  };

  return (
    <div className="min-h-screen bg-zinc-950 text-zinc-50 flex items-center justify-center p-8">
      <div className="w-full max-w-md bg-zinc-900/40 backdrop-blur-md border border-zinc-800/80 rounded-2xl p-8 shadow-2xl transition-all duration-300 hover:shadow-violet-950/10 hover:border-zinc-700/80">
        <form onSubmit={handleSubmit(onSubmit)} className="space-y-6">
          <div>
            <h2 className="text-2xl font-extrabold tracking-tight bg-gradient-to-r from-white via-zinc-200 to-zinc-400 bg-clip-text text-transparent py-1">
              Create Project
            </h2>
            <p className="text-zinc-400 text-sm mt-1">Add a new project to your workspace</p>
          </div>

          {error && (
            <div className="rounded-lg bg-red-950/30 border border-red-800/50 p-3 text-red-400 text-sm text-center">
              {error}
            </div>
          )}

          <div className="space-y-1">
            <label className="block text-sm font-medium text-zinc-300">Name</label>
            <input 
              {...register("name", { required: true })} 
              className="w-full rounded-lg bg-zinc-950/60 border border-zinc-800/80 p-2.5 text-zinc-100 placeholder-zinc-500 focus:outline-none focus:ring-2 focus:ring-violet-500/50 focus:border-violet-500 transition-all duration-200" 
              placeholder="Project name"
            />
          </div>

          <div className="space-y-1">
            <label className="block text-sm font-medium text-zinc-300">Description</label>
            <textarea 
              {...register("description")} 
              rows={4}
              className="w-full rounded-lg bg-zinc-950/60 border border-zinc-800/80 p-2.5 text-zinc-100 placeholder-zinc-500 focus:outline-none focus:ring-2 focus:ring-violet-500/50 focus:border-violet-500 transition-all duration-200" 
              placeholder="Describe your project"
            />
          </div>

          <div className="flex space-x-4 pt-2">
            <Link 
              href="/projects" 
              className="flex-1 text-center rounded-lg border border-zinc-800 hover:border-zinc-700 text-zinc-300 hover:text-white font-semibold p-2.5 transition-all duration-200"
            >
              Cancel
            </Link>
            <button 
              type="submit" 
              disabled={isLoading}
              className="flex-1 rounded-lg bg-gradient-to-r from-violet-600 to-indigo-600 hover:from-violet-500 hover:to-indigo-500 text-white font-semibold p-2.5 shadow-[0_0_15px_rgba(124,58,237,0.3)] hover:shadow-[0_0_20px_rgba(124,58,237,0.5)] transition-all duration-300 hover:scale-[1.02] active:scale-[0.98] disabled:opacity-50 disabled:cursor-not-allowed cursor-pointer"
            >
              {isLoading ? "Saving..." : "Save Project"}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
}
