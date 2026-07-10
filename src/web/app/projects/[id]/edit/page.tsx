'use client';
import { useForm } from 'react-hook-form';
import { useEffect, use } from 'react';
import { api } from '@/lib/api-client';

export default function EditProjectPage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = use(params);
  const { register, handleSubmit, reset } = useForm();
  
  useEffect(() => {
    api.get<any>(`/projects/${id}`).then(reset);
  }, [id, reset]);
  
  const onSubmit = async (data: any) => {
    await api.put(`/projects/${id}`, { name: data.name, description: data.description, status: "Active" });
    window.location.href = "/projects";
  };
  
  return (
    <div className="min-h-screen bg-gray-50 p-8 text-black">
      <form onSubmit={handleSubmit(onSubmit)} className="mx-auto max-w-md bg-white rounded-xl p-6 shadow-sm border border-gray-100">
        <h2 className="text-xl font-bold mb-4">Edit Project</h2>
        <div className="mb-4">
          <label className="block text-sm font-medium text-gray-700">Name</label>
          <input {...register("name", { required: true })} className="w-full border rounded-md p-2 mt-1 text-black bg-white" />
        </div>
        <div className="mb-6">
          <label className="block text-sm font-medium text-gray-700">Description</label>
          <textarea {...register("description")} className="w-full border rounded-md p-2 mt-1 text-black bg-white" />
        </div>
        <button type="submit" className="w-full bg-blue-600 text-white rounded-md p-2 font-semibold hover:bg-blue-700 cursor-pointer">Update Project</button>
      </form>
    </div>
  );
}
