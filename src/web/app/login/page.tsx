'use client';
import { useForm } from 'react-hook-form';
import { useState } from 'react';
import { api } from '@/lib/api-client';
import { useTenant } from '@/context/tenant-provider';

export default function LoginPage() {
  const { register, handleSubmit } = useForm();
  const { currentTenant } = useTenant();
  const [error, setError] = useState<string | null>(null);
  
  const onSubmit = async (data: any) => {
    try {
      const res: any = await api.post('/auth/login', data);
      localStorage.setItem("auth-token", res.token);
      window.location.href = "/projects";
    } catch (err: any) {
      setError(err.message || "Invalid credentials");
    }
  };
  
  return (
    <div className="flex h-screen items-center justify-center bg-gray-50">
      <form onSubmit={handleSubmit(onSubmit)} className="w-96 rounded-xl bg-white p-8 shadow-md border border-gray-100">
        <h2 className="text-2xl font-bold text-gray-800">Sign In</h2>
        <p className="text-sm text-gray-500 mb-6">{currentTenant ? currentTenant.name : "Platform Portal"}</p>
        {error && <p className="text-red-500 text-sm mb-4">{error}</p>}
        
        <div className="mb-4">
          <label className="block text-sm font-medium text-gray-700">Email</label>
          <input type="email" {...register("email", { required: true })} className="mt-1 w-full rounded-md border p-2 text-black" />
        </div>
        <div className="mb-6">
          <label className="block text-sm font-medium text-gray-700">Password</label>
          <input type="password" {...register("password", { required: true })} className="mt-1 w-full rounded-md border p-2 text-black" />
        </div>
        
        <button type="submit" className="w-full rounded-md bg-blue-600 p-2 text-white font-semibold hover:bg-blue-700 cursor-pointer">Sign In</button>
      </form>
    </div>
  );
}
