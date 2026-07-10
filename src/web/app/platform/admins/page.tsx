'use client';

import { useEffect, useState } from 'react';
import Link from 'next/link';
import { useRouter } from 'next/navigation';
import { Button } from '@/components/ui/button';
import { Badge } from '@/components/ui/badge';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from '@/components/ui/table';
import {
  AlertDialog,
  AlertDialogAction,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
  AlertDialogTrigger,
} from '@/components/ui/alert-dialog';
import { usePlatformAdminsStore } from '@/store/platform-admins-store';
import { useAuthStore } from '@/store/auth-store';
import { toast } from 'sonner';
import { format } from 'date-fns';
import { Plus, Shield, ShieldOff, Eye } from 'lucide-react';

export default function PlatformAdminsPage() {
  const router = useRouter();
  const initializeAuth = useAuthStore((state) => state.initialize);
  const isPlatformAdmin = useAuthStore((state) => state.isPlatformAdmin);
  const currentUser = useAuthStore((state) => state.currentUser);
  const [authChecked, setAuthChecked] = useState(false);
  const [mounted, setMounted] = useState(false);
  const [initialFetchStarted, setInitialFetchStarted] = useState(false);

  useEffect(() => {
    setMounted(true);
  }, []);

  useEffect(() => {
    if (authChecked && isPlatformAdmin) {
      setInitialFetchStarted(true);
    }
  }, [authChecked, isPlatformAdmin]);

  const admins = usePlatformAdminsStore((state) => state.admins);
  const isLoading = usePlatformAdminsStore((state) => state.isLoading);
  const error = usePlatformAdminsStore((state) => state.error);
  const fetchAdmins = usePlatformAdminsStore((state) => state.fetchAdmins);
  const revoke = usePlatformAdminsStore((state) => state.revoke);

  useEffect(() => {
    initializeAuth();
    setAuthChecked(true);
  }, [initializeAuth]);

  useEffect(() => {
    if (authChecked) {
      if (!isPlatformAdmin) {
        router.push('/');
      } else {
        fetchAdmins();
      }
    }
  }, [authChecked, isPlatformAdmin, router, fetchAdmins]);

  const handleRevoke = async (id: string, name: string) => {
    try {
      await revoke(id);
      toast.success(`Platform admin access revoked for ${name}`);
    } catch (err: any) {
      toast.error(err.message || 'Failed to revoke platform admin access');
    }
  };

  if (!authChecked || !isPlatformAdmin) {
    return (
      <div className="flex h-screen items-center justify-center bg-zinc-950 text-zinc-400">
        <div className="flex flex-col items-center space-y-2">
          <div className="h-8 w-8 animate-spin rounded-full border-4 border-violet-500 border-t-transparent" />
          <p className="text-sm">Verifying authorization...</p>
        </div>
      </div>
    );
  }

  return (
    <div className="min-h-screen bg-zinc-950 text-zinc-50 p-8">
      <div className="mx-auto max-w-6xl space-y-6">
        <div className="flex items-center justify-between">
          <div>
            <h1 className="text-3xl font-extrabold tracking-tight bg-gradient-to-r from-white via-zinc-200 to-zinc-400 bg-clip-text text-transparent py-1">
              Platform Admins
            </h1>
            <p className="text-zinc-400 text-sm mt-1">Manage platform-wide administrator access</p>
          </div>
          <Button asChild className="rounded-lg bg-gradient-to-r from-violet-600 to-indigo-600 hover:from-violet-500 hover:to-indigo-500 px-4 py-2 text-white font-semibold shadow-[0_0_15px_rgba(124,58,237,0.3)] hover:shadow-[0_0_20px_rgba(124,58,237,0.5)] transition-all duration-300 hover:scale-[1.02] active:scale-[0.98]">
            <Link href="/platform/admins/new">
              <Plus className="mr-2 h-4 w-4" />
              Add Platform Admin
            </Link>
          </Button>
        </div>

        {error && (
          <div className="rounded-lg bg-red-950/30 border border-red-800/50 p-4 text-red-400 text-sm">
            {error}
          </div>
        )}

        <Card className="bg-zinc-900/40 backdrop-blur-md border border-zinc-800/80 rounded-2xl shadow-2xl overflow-hidden">
          <CardHeader className="border-b border-zinc-800/60 pb-4">
            <CardTitle className="flex items-center gap-2 text-lg font-semibold text-zinc-200">
              <Shield className="h-5 w-5 text-violet-400" />
              Platform Administrators
            </CardTitle>
          </CardHeader>
          <CardContent className="p-0">
            {(isLoading || !initialFetchStarted) && admins.length === 0 ? (
              <div className="py-12 flex justify-center text-zinc-400">
                <div className="flex flex-col items-center space-y-2">
                  <div className="h-6 w-6 animate-spin rounded-full border-2 border-violet-500 border-t-transparent" />
                  <p className="text-sm">Loading administrators...</p>
                </div>
              </div>
            ) : admins.length === 0 ? (
              <p className="py-12 text-center text-zinc-400">No platform admins found.</p>
            ) : (
              <div className="overflow-x-auto">
                <Table>
                  <TableHeader className="bg-zinc-900/60">
                    <TableRow className="border-b border-zinc-800 hover:bg-transparent">
                      <TableHead className="text-zinc-300 font-semibold py-4">Name</TableHead>
                      <TableHead className="text-zinc-300 font-semibold py-4">Email</TableHead>
                      <TableHead className="text-zinc-300 font-semibold py-4">Status</TableHead>
                      <TableHead className="text-zinc-300 font-semibold py-4">Granted By</TableHead>
                      <TableHead className="text-zinc-300 font-semibold py-4">Granted Date</TableHead>
                      <TableHead className="text-zinc-300 font-semibold py-4">Revoked Date</TableHead>
                      <TableHead className="text-zinc-300 font-semibold py-4 text-right">Actions</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {admins.map((admin) => {
                      const displayName = [admin.firstName, admin.lastName].filter(Boolean).join(' ') || 'Unknown';
                      const isSelf = currentUser && admin.email?.toLowerCase() === currentUser.email?.toLowerCase();
                      return (
                        <TableRow key={admin.id} className="border-b border-zinc-800/60 transition-colors hover:bg-zinc-800/30">
                          <TableCell className="font-medium text-zinc-200 py-4">{displayName}</TableCell>
                          <TableCell className="text-zinc-400 py-4">{admin.email}</TableCell>
                          <TableCell className="py-4">
                            <Badge className="capitalize rounded-md px-2 py-0.5 text-xs font-semibold" variant={admin.status === 'active' ? 'default' : 'secondary'}>
                              {admin.status}
                            </Badge>
                          </TableCell>
                          <TableCell className="text-zinc-300 py-4">{admin.createdBy}</TableCell>
                          <TableCell className="text-zinc-400 py-4">
                            {admin.createdAt && mounted ? format(new Date(admin.createdAt), 'PP') : '—'}
                          </TableCell>
                          <TableCell className="text-zinc-400 py-4">
                            {admin.revokedAt && mounted ? format(new Date(admin.revokedAt), 'PP') : '—'}
                          </TableCell>
                          <TableCell className="text-right py-4">
                            <div className="flex items-center justify-end gap-2 px-2">
                              <Button variant="ghost" size="sm" asChild className="hover:bg-zinc-800 hover:text-zinc-200 text-zinc-400 transition-colors">
                                <Link href={`/platform/admins/${admin.id}`}>
                                  <Eye className="h-4 w-4" />
                                </Link>
                              </Button>
                              {admin.status === 'active' && (
                                <AlertDialog>
                                  <AlertDialogTrigger asChild>
                                    <Button
                                      variant="ghost"
                                      size="sm"
                                      disabled={!!isSelf}
                                      title={isSelf ? "You cannot revoke your own admin status" : undefined}
                                      className="text-red-400 hover:text-red-300 hover:bg-red-950/20 transition-colors disabled:opacity-50 disabled:cursor-not-allowed"
                                    >
                                      <ShieldOff className="h-4 w-4" />
                                    </Button>
                                  </AlertDialogTrigger>
                                  <AlertDialogContent className="bg-zinc-900 border border-zinc-800 text-zinc-100">
                                    <AlertDialogHeader>
                                      <AlertDialogTitle className="text-zinc-100">Revoke Platform Admin Access</AlertDialogTitle>
                                      <AlertDialogDescription className="text-zinc-400">
                                        Are you sure you want to revoke platform admin access for{' '}
                                        <strong className="text-zinc-200">{displayName}</strong>? They will no longer be able
                                        to access the admin area.
                                      </AlertDialogDescription>
                                    </AlertDialogHeader>
                                    <AlertDialogFooter>
                                      <AlertDialogCancel className="bg-zinc-800 hover:bg-zinc-700 border-zinc-700 text-zinc-200">Cancel</AlertDialogCancel>
                                      <AlertDialogAction
                                        onClick={() => handleRevoke(admin.id, displayName)}
                                        disabled={!!isSelf}
                                        className="bg-red-600 text-white hover:bg-red-500"
                                      >
                                        Revoke Access
                                      </AlertDialogAction>
                                    </AlertDialogFooter>
                                  </AlertDialogContent>
                                </AlertDialog>
                              )}
                            </div>
                          </TableCell>
                        </TableRow>
                      );
                    })}
                  </TableBody>
                </Table>
              </div>
            )}
          </CardContent>
        </Card>
      </div>
    </div>
  );
}
