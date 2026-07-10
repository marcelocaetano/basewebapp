'use client';
import { useForm } from 'react-hook-form';
import { useState } from 'react';
import { useRouter } from 'next/navigation';
import { api } from '@/lib/api-client';
import { useTenant } from '@/context/tenant-provider';

export default function LoginPage() {
  const { register, handleSubmit } = useForm();
  const { currentTenant } = useTenant();
  const [error, setError] = useState<string | null>(null);
  const [isLoading, setIsLoading] = useState(false);
  const router = useRouter();
  
  const onSubmit = async (data: any) => {
    setIsLoading(true);
    setError(null);
    try {
      const res: any = await api.post('/auth/login', data);
      localStorage.setItem("auth-token", res.token);
      localStorage.setItem("refresh-token", res.refreshToken);
      router.push("/projects");
    } catch (err: any) {
      setError(err.message || "Invalid credentials");
    } finally {
      setIsLoading(false);
    }
  };
  
  return (
    <div className="flex h-screen items-center justify-center bg-zinc-950 text-zinc-50 px-4">
      <div className="w-full max-w-md rounded-2xl bg-zinc-900/40 backdrop-blur-md border border-zinc-800/80 p-8 shadow-2xl transition-all duration-300 hover:shadow-violet-950/10 hover:border-zinc-700/80">
        <form onSubmit={handleSubmit(onSubmit)} className="space-y-6">
          <div className="text-center">
            <h2 className="text-3xl font-extrabold tracking-tight bg-gradient-to-r from-white via-zinc-200 to-zinc-400 bg-clip-text text-transparent py-1">
              Sign In
            </h2>
            <p className="text-sm text-zinc-400 mt-2">
              {currentTenant ? currentTenant.name : "Platform Portal"}
            </p>
          </div>

          {error && (
            <div className="rounded-lg bg-red-950/30 border border-red-800/50 p-3 text-red-400 text-sm text-center">
              {error}
            </div>
          )}
          
          <div className="space-y-1">
            <label className="block text-sm font-medium text-zinc-300">Email Address</label>
            <input 
              type="email" 
              {...register("email", { required: true })} 
              className="w-full rounded-lg bg-zinc-950/60 border border-zinc-800/80 p-2.5 text-zinc-100 placeholder-zinc-500 focus:outline-none focus:ring-2 focus:ring-violet-500/50 focus:border-violet-500 transition-all duration-200" 
              placeholder="name@domain.com"
            />
          </div>

          <div className="space-y-1">
            <label className="block text-sm font-medium text-zinc-300">Password</label>
            <input 
              type="password" 
              {...register("password", { required: true })} 
              className="w-full rounded-lg bg-zinc-950/60 border border-zinc-800/80 p-2.5 text-zinc-100 placeholder-zinc-500 focus:outline-none focus:ring-2 focus:ring-violet-500/50 focus:border-violet-500 transition-all duration-200" 
              placeholder="••••••••"
            />
          </div>
          
          <button 
            type="submit" 
            disabled={isLoading}
            className="w-full rounded-lg bg-gradient-to-r from-violet-600 to-indigo-600 hover:from-violet-500 hover:to-indigo-500 text-white font-semibold p-2.5 shadow-[0_0_15px_rgba(124,58,237,0.3)] hover:shadow-[0_0_20px_rgba(124,58,237,0.5)] transition-all duration-300 hover:scale-[1.02] active:scale-[0.98] cursor-pointer disabled:opacity-50 disabled:cursor-not-allowed"
          >
            {isLoading ? "Signing In..." : "Sign In"}
          </button>
        </form>
      </div>
    </div>
  );
}
