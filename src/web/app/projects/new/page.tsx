'use client';
import { useForm } from 'react-hook-form';
import { api } from '@/lib/api-client';

export default function NewProjectPage() {
  const { register, handleSubmit } = useForm();
  const onSubmit = async (data: any) => {
    await api.post('/projects', data);
    window.location.href = "/projects";
  };
  return (
    <div className="min-h-screen bg-gray-50 p-8 text-black">
      <form onSubmit={handleSubmit(onSubmit)} className="mx-auto max-w-md bg-white rounded-xl p-6 shadow-sm border border-gray-100">
        <h2 className="text-xl font-bold mb-4">Create Project</h2>
        <div className="mb-4">
          <label className="block text-sm font-medium text-gray-700">Name</label>
          <input {...register("name", { required: true })} className="w-full border rounded-md p-2 mt-1 text-black bg-white" />
        </div>
        <div className="mb-6">
          <label className="block text-sm font-medium text-gray-700">Description</label>
          <textarea {...register("description")} className="w-full border rounded-md p-2 mt-1 text-black bg-white" />
        </div>
        <button type="submit" className="w-full bg-blue-600 text-white rounded-md p-2 font-semibold hover:bg-blue-700 cursor-pointer">Save Project</button>
      </form>
    </div>
  );
}
