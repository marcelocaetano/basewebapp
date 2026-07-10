'use client';
import { useEffect, useState } from 'react';
import { api } from '@/lib/api-client';
import Link from 'next/link';

interface Project {
  id: string;
  name: string;
  description: string;
  status: number;
}

export default function ProjectsPage() {
  const [projects, setProjects] = useState<Project[]>([]);
  
  useEffect(() => {
    api.get<Project[]>('/projects').then(setProjects);
  }, []);
  
  return (
    <div className="min-h-screen bg-gray-50 p-8 text-black">
      <div className="mx-auto max-w-4xl bg-white rounded-xl shadow-sm border border-gray-100 p-6">
        <div className="flex justify-between items-center mb-6">
          <h1 className="text-2xl font-bold">Projects</h1>
          <Link href="/projects/new" className="rounded-md bg-blue-600 px-4 py-2 text-white font-semibold hover:bg-blue-700">
            New Project
          </Link>
        </div>
        
        <ul className="divide-y divide-gray-200">
          {projects.map((p) => (
            <li key={p.id} className="py-4 flex justify-between items-center">
              <div>
                <h3 className="font-semibold">{p.name}</h3>
                <p className="text-sm text-gray-500">{p.description}</p>
              </div>
              <Link href={`/projects/${p.id}/edit`} className="text-blue-600 hover:underline">
                Edit
              </Link>
            </li>
          ))}
        </ul>
      </div>
    </div>
  );
}
