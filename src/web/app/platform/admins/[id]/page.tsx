'use client';

import { useEffect, useMemo, useState } from 'react';
import { useParams, useRouter } from 'next/navigation';
import Link from 'next/link';
import { Button } from '@/components/ui/button';
import { Badge } from '@/components/ui/badge';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { Label } from '@/components/ui/label';
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from '@/components/ui/select';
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
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from '@/components/ui/dialog';
import { Separator } from '@/components/ui/separator';
import { usePlatformAdminsStore } from '@/store/platform-admins-store';
import { useTenantsStore } from '@/store/tenants-store';
import { useAuthStore } from '@/store/auth-store';
import { toast } from 'sonner';
import { format } from 'date-fns';
import { ArrowLeft, Shield, ShieldOff, Building2, Plus, Trash2 } from 'lucide-react';

export default function PlatformAdminDetailPage() {
  const params = useParams();
  const router = useRouter();
  const id = params.id as string;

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
  const fetchAdmins = usePlatformAdminsStore((state) => state.fetchAdmins);
  const memberships = usePlatformAdminsStore((state) => state.memberships);
  const fetchMemberships = usePlatformAdminsStore((state) => state.fetchMemberships);
  const addMembership = usePlatformAdminsStore((state) => state.addMembership);
  const removeMembership = usePlatformAdminsStore((state) => state.removeMembership);
  const revoke = usePlatformAdminsStore((state) => state.revoke);
  const isAdminsLoading = usePlatformAdminsStore((state) => state.isLoading);
  const adminsError = usePlatformAdminsStore((state) => state.error);

  const tenants = useTenantsStore((state) => state.tenants);
  const fetchTenants = useTenantsStore((state) => state.fetchTenants);

  const [addTenantOpen, setAddTenantOpen] = useState(false);
  const [selectedTenantId, setSelectedTenantId] = useState('');
  const [selectedRole, setSelectedRole] = useState('admin');
  const [actionSubmitting, setActionSubmitting] = useState(false);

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
        fetchTenants();
        if (id) {
          fetchMemberships(id);
        }
      }
    }
  }, [authChecked, isPlatformAdmin, router, fetchAdmins, fetchTenants, fetchMemberships, id]);

  const admin = useMemo(() => admins.find((a) => a.id === id), [admins, id]);

  const adminDisplayName = useMemo(() => {
    if (!admin) return 'Unknown';
    return [admin.firstName, admin.lastName].filter(Boolean).join(' ') || 'Unknown';
  }, [admin]);

  const isSelf = useMemo(() => {
    if (!admin || !currentUser) return false;
    return admin.email?.toLowerCase() === currentUser.email?.toLowerCase();
  }, [admin, currentUser]);

  const linkedTenantIds = useMemo(
    () => new Set(memberships.map((m) => m.tenantId)),
    [memberships]
  );

  const availableTenants = useMemo(
    () => tenants.filter((t) => t.status === 'active' && !linkedTenantIds.has(t.id)),
    [tenants, linkedTenantIds]
  );

  const handleRevoke = async () => {
    if (!admin) return;
    setActionSubmitting(true);
    try {
      await revoke(admin.id);
      toast.success('Platform admin access revoked');
    } catch (err: any) {
      toast.error(err.message || 'Failed to revoke platform admin access');
    } finally {
      setActionSubmitting(false);
    }
  };

  const handleAddMembership = async () => {
    if (!admin || !selectedTenantId) return;
    setActionSubmitting(true);
    try {
      await addMembership(admin.id, selectedTenantId, selectedRole);
      toast.success('Tenant membership added');
      setSelectedTenantId('');
      setSelectedRole('admin');
      setAddTenantOpen(false);
    } catch (err: any) {
      toast.error(err.message || 'Failed to add tenant membership');
    } finally {
      setActionSubmitting(false);
    }
  };

  const handleRemoveMembership = async (membershipId: string, tenantName: string) => {
    if (!admin) return;
    setActionSubmitting(true);
    try {
      await removeMembership(admin.id, membershipId);
      toast.success(`Removed membership for ${tenantName}`);
    } catch (err: any) {
      toast.error(err.message || 'Failed to remove tenant membership');
    } finally {
      setActionSubmitting(false);
    }
  };

  if (!authChecked || !isPlatformAdmin || ((isAdminsLoading || !initialFetchStarted) && !admin)) {
    return (
      <div className="flex h-screen items-center justify-center bg-zinc-950 text-zinc-400">
        <div className="flex flex-col items-center space-y-2">
          <div className="h-8 w-8 animate-spin rounded-full border-4 border-violet-500 border-t-transparent" />
          <p className="text-sm">
            {!authChecked || !isPlatformAdmin ? 'Verifying authorization...' : 'Loading details...'}
          </p>
        </div>
      </div>
    );
  }

  if (!admin) {
    return (
      <div className="flex h-screen flex-col items-center justify-center bg-zinc-950 text-zinc-400">
        <p className="text-lg font-semibold text-zinc-200 mb-4">Platform administrator not found</p>
        <Button asChild variant="outline" className="bg-zinc-900 border-zinc-800 text-zinc-200 hover:bg-zinc-800">
          <Link href="/platform/admins">
            <ArrowLeft className="mr-2 h-4 w-4" />
            Back to Platform Admins
          </Link>
        </Button>
      </div>
    );
  }

  const roleBadgeVariant = (role: string): "default" | "secondary" | "outline" => {
    switch (role?.toLowerCase()) {
      case 'admin':
        return 'default';
      case 'manager':
        return 'secondary';
      default:
        return 'outline';
    }
  };

  return (
    <div className="min-h-screen bg-zinc-950 text-zinc-50 p-8">
      <div className="mx-auto max-w-6xl space-y-6">
        {/* Header */}
        <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-4 pb-4 border-b border-zinc-800/60">
          <div className="flex items-center gap-4">
            <Button variant="ghost" size="icon" asChild className="hover:bg-zinc-800 hover:text-zinc-200 text-zinc-400 transition-colors">
              <Link href="/platform/admins">
                <ArrowLeft className="h-4 w-4" />
              </Link>
            </Button>
            <div>
              <div className="flex items-center gap-3">
                <h1 className="text-3xl font-extrabold tracking-tight bg-gradient-to-r from-white via-zinc-200 to-zinc-400 bg-clip-text text-transparent py-1">
                  {adminDisplayName}
                </h1>
                <Badge className="capitalize rounded-md px-2 py-0.5 text-xs font-semibold" variant={admin.status === 'active' ? 'default' : 'secondary'}>
                  {admin.status}
                </Badge>
              </div>
              <p className="text-zinc-400 text-sm mt-0.5">{admin.email}</p>
            </div>
          </div>
          <div className="flex items-center gap-2">
            {admin.status === 'active' && (
              <AlertDialog>
                <AlertDialogTrigger asChild>
                  <Button
                    variant="destructive"
                    disabled={isSelf}
                    title={isSelf ? "You cannot revoke your own admin status" : undefined}
                    className="bg-red-600 hover:bg-red-500 text-white font-semibold shadow-[0_0_15px_rgba(220,38,38,0.2)] hover:shadow-[0_0_20px_rgba(220,38,38,0.4)] transition-all duration-300 disabled:opacity-50 disabled:cursor-not-allowed"
                  >
                    <ShieldOff className="mr-2 h-4 w-4" />
                    Revoke Access
                  </Button>
                </AlertDialogTrigger>
                <AlertDialogContent className="bg-zinc-900 border border-zinc-800 text-zinc-100">
                  <AlertDialogHeader>
                    <AlertDialogTitle className="text-zinc-100">Revoke Platform Admin Access</AlertDialogTitle>
                    <AlertDialogDescription className="text-zinc-400">
                      Are you sure you want to revoke platform admin access for{' '}
                      <strong className="text-zinc-200">{adminDisplayName}</strong>? They will no longer be able to access the admin area.
                    </AlertDialogDescription>
                  </AlertDialogHeader>
                  <AlertDialogFooter>
                    <AlertDialogCancel className="bg-zinc-800 hover:bg-zinc-700 border-zinc-700 text-zinc-200">Cancel</AlertDialogCancel>
                    <AlertDialogAction
                      onClick={handleRevoke}
                      disabled={actionSubmitting || isSelf}
                      className="bg-red-600 text-white hover:bg-red-500"
                    >
                      {actionSubmitting ? 'Revoking...' : 'Revoke Access'}
                    </AlertDialogAction>
                  </AlertDialogFooter>
                </AlertDialogContent>
              </AlertDialog>
            )}
          </div>
        </div>

        {adminsError && (
          <div className="rounded-lg bg-red-950/30 border border-red-800/50 p-4 text-red-400 text-sm">
            {adminsError}
          </div>
        )}

        <div className="grid gap-6 lg:grid-cols-3">
          <div className="lg:col-span-2 space-y-6">
            {/* Tenant Memberships */}
            <Card className="bg-zinc-900/40 backdrop-blur-md border border-zinc-800/80 rounded-2xl shadow-2xl overflow-hidden">
              <CardHeader className="border-b border-zinc-800/60 pb-4 flex flex-row items-center justify-between">
                <div>
                  <CardTitle className="flex items-center gap-2 text-lg font-semibold text-zinc-200">
                    <Building2 className="h-5 w-5 text-violet-400" />
                    Tenant Memberships
                  </CardTitle>
                  <CardDescription className="text-zinc-400 text-xs mt-1">Tenants this admin has access to</CardDescription>
                </div>
                <Button
                  variant="outline"
                  size="sm"
                  disabled={availableTenants.length === 0}
                  title={availableTenants.length === 0 ? 'This admin is already a member of all active tenants' : undefined}
                  onClick={() => setAddTenantOpen(!addTenantOpen)}
                  className="bg-zinc-900 border-zinc-800 text-zinc-200 hover:bg-zinc-800 transition-colors"
                >
                  <Plus className="mr-2 h-4 w-4 text-violet-400" />
                  Add to Tenant
                </Button>
              </CardHeader>
              <CardContent className="p-6 space-y-4">
                <Dialog open={addTenantOpen} onOpenChange={setAddTenantOpen}>
                  <DialogContent className="bg-zinc-900 border border-zinc-800 text-zinc-100 sm:max-w-md">
                    <DialogHeader>
                      <DialogTitle className="text-zinc-100 flex items-center gap-2">
                        <Building2 className="h-5 w-5 text-violet-400" />
                        Add Tenant Membership
                      </DialogTitle>
                      <DialogDescription className="text-zinc-400 text-xs">
                        Associate this administrator with a new tenant.
                      </DialogDescription>
                    </DialogHeader>
                    <div className="space-y-4 py-2">
                      <div className="space-y-2">
                        <Label className="text-zinc-400 text-xs">Tenant</Label>
                        <Select value={selectedTenantId} onValueChange={setSelectedTenantId}>
                          <SelectTrigger className="bg-zinc-900 border-zinc-800 text-zinc-200">
                            <SelectValue placeholder="Select a tenant..." />
                          </SelectTrigger>
                          <SelectContent className="bg-zinc-900 border-zinc-800 text-zinc-200">
                            {availableTenants.map((t) => (
                              <SelectItem key={t.id} value={t.id} className="focus:bg-zinc-800 focus:text-zinc-100 hover:bg-zinc-800">
                                {t.name}
                              </SelectItem>
                            ))}
                          </SelectContent>
                        </Select>
                      </div>
                      <div className="space-y-2">
                        <Label className="text-zinc-400 text-xs">Role</Label>
                        <Select
                          value={selectedRole}
                          onValueChange={setSelectedRole}
                        >
                          <SelectTrigger className="bg-zinc-900 border-zinc-800 text-zinc-200">
                            <SelectValue />
                          </SelectTrigger>
                          <SelectContent className="bg-zinc-900 border-zinc-800 text-zinc-200">
                            <SelectItem value="admin" className="focus:bg-zinc-800 focus:text-zinc-100">Admin</SelectItem>
                            <SelectItem value="manager" className="focus:bg-zinc-800 focus:text-zinc-100">Manager</SelectItem>
                            <SelectItem value="member" className="focus:bg-zinc-800 focus:text-zinc-100">Member</SelectItem>
                            <SelectItem value="external" className="focus:bg-zinc-800 focus:text-zinc-100">External</SelectItem>
                          </SelectContent>
                        </Select>
                      </div>
                    </div>
                    <DialogFooter className="sm:justify-end gap-2 pt-2">
                      <Button
                        variant="outline"
                        onClick={() => setAddTenantOpen(false)}
                        className="bg-zinc-900 border-zinc-800 text-zinc-400 hover:bg-zinc-800 hover:text-zinc-200"
                      >
                        Cancel
                      </Button>
                      <Button
                        disabled={!selectedTenantId || actionSubmitting}
                        onClick={handleAddMembership}
                        className="bg-violet-600 text-white hover:bg-violet-500 font-semibold"
                      >
                        {actionSubmitting ? 'Adding...' : 'Add Membership'}
                      </Button>
                    </DialogFooter>
                  </DialogContent>
                </Dialog>

                {memberships.length === 0 ? (
                  <p className="py-8 text-center text-sm text-zinc-400">
                    No tenant memberships. Click &quot;Add to Tenant&quot; to associate this admin with a tenant.
                  </p>
                ) : (
                  <div className="overflow-x-auto -mx-6">
                    <Table>
                      <TableHeader className="bg-zinc-900/60">
                        <TableRow className="border-b border-zinc-800 hover:bg-transparent">
                          <TableHead className="text-zinc-300 font-semibold px-6 py-3">Tenant</TableHead>
                          <TableHead className="text-zinc-300 font-semibold px-6 py-3">Role</TableHead>
                          <TableHead className="text-zinc-300 font-semibold px-6 py-3">Status</TableHead>
                          <TableHead className="text-zinc-300 font-semibold px-6 py-3">Joined</TableHead>
                          <TableHead className="text-zinc-300 font-semibold px-6 py-3 text-right">Actions</TableHead>
                        </TableRow>
                      </TableHeader>
                      <TableBody>
                        {memberships.map((membership) => {
                          return (
                            <TableRow key={membership.id} className="border-b border-zinc-800/60 transition-colors hover:bg-zinc-800/30">
                              <TableCell className="font-semibold px-6 py-4 text-zinc-200">
                                {membership.tenantName || 'Unknown Tenant'}
                              </TableCell>
                              <TableCell className="px-6 py-4">
                                <Badge className="capitalize rounded-md px-2 py-0.5 text-xs font-semibold" variant={roleBadgeVariant(membership.role)}>
                                  {membership.role}
                                </Badge>
                              </TableCell>
                              <TableCell className="px-6 py-4">
                                <Badge className="capitalize rounded-md px-2 py-0.5 text-xs font-semibold" variant={membership.status === 'active' ? 'default' : 'secondary'}>
                                  {membership.status}
                                </Badge>
                              </TableCell>
                              <TableCell className="px-6 py-4 text-zinc-400 text-sm">
                                {membership.joinedAt && mounted ? format(new Date(membership.joinedAt), 'PP') : '—'}
                              </TableCell>
                              <TableCell className="text-right px-6 py-4">
                                <AlertDialog>
                                  <AlertDialogTrigger asChild>
                                    <Button
                                      variant="ghost"
                                      size="sm"
                                      className="text-red-400 hover:text-red-300 hover:bg-red-950/20 transition-colors"
                                    >
                                      <Trash2 className="h-4 w-4" />
                                    </Button>
                                  </AlertDialogTrigger>
                                  <AlertDialogContent className="bg-zinc-900 border border-zinc-800 text-zinc-100">
                                    <AlertDialogHeader>
                                      <AlertDialogTitle className="text-zinc-100">Remove Tenant Membership</AlertDialogTitle>
                                      <AlertDialogDescription className="text-zinc-400">
                                        Are you sure you want to remove {adminDisplayName} from{' '}
                                        <strong className="text-zinc-200">{membership.tenantName || 'this tenant'}</strong>? They will
                                        lose access to this tenant.
                                      </AlertDialogDescription>
                                    </AlertDialogHeader>
                                    <AlertDialogFooter>
                                      <AlertDialogCancel className="bg-zinc-800 hover:bg-zinc-700 border-zinc-700 text-zinc-200">Cancel</AlertDialogCancel>
                                      <AlertDialogAction
                                        onClick={() => handleRemoveMembership(membership.id, membership.tenantName)}
                                        disabled={actionSubmitting}
                                        className="bg-red-600 text-white hover:bg-red-500"
                                      >
                                        Remove
                                      </AlertDialogAction>
                                    </AlertDialogFooter>
                                  </AlertDialogContent>
                                </AlertDialog>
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

            {/* Notes */}
            {admin.notes && (
              <Card className="bg-zinc-900/40 backdrop-blur-md border border-zinc-800/80 rounded-2xl shadow-2xl">
                <CardHeader>
                  <CardTitle className="text-lg font-semibold text-zinc-200">Notes</CardTitle>
                </CardHeader>
                <CardContent>
                  <p className="text-sm text-zinc-300 whitespace-pre-wrap">{admin.notes}</p>
                </CardContent>
              </Card>
            )}
          </div>

          {/* Sidebar */}
          <div className="space-y-6">
            <Card className="bg-zinc-900/40 backdrop-blur-md border border-zinc-800/80 rounded-2xl shadow-2xl">
              <CardHeader className="border-b border-zinc-800/60 pb-4">
                <CardTitle className="flex items-center gap-2 text-lg font-semibold text-zinc-200">
                  <Shield className="h-5 w-5 text-violet-400" />
                  Admin Details
                </CardTitle>
              </CardHeader>
              <CardContent className="p-6 space-y-4 text-sm">
                <div>
                  <p className="text-zinc-500 text-xs">Email</p>
                  <p className="font-semibold text-zinc-200 mt-1">{admin.email}</p>
                </div>
                <div>
                  <p className="text-zinc-500 text-xs">Person ID</p>
                  <p className="font-medium text-zinc-300 mt-1 break-all font-mono">{admin.personId}</p>
                </div>
                <Separator className="bg-zinc-800" />
                <div>
                  <p className="text-zinc-500 text-xs">Granted By</p>
                  <p className="font-semibold text-zinc-200 mt-1">{admin.createdBy}</p>
                </div>
                <div>
                  <p className="text-zinc-500 text-xs">Granted Date</p>
                  <p className="font-medium text-zinc-300 mt-1">
                    {admin.createdAt && mounted ? format(new Date(admin.createdAt), 'PPP') : '—'}
                  </p>
                </div>
                {admin.revokedAt && (
                  <>
                    <Separator className="bg-zinc-800" />
                    <div>
                      <p className="text-zinc-500 text-xs">Revoked By</p>
                      <p className="font-semibold text-zinc-200 mt-1">{admin.revokedBy ?? '—'}</p>
                    </div>
                    <div>
                      <p className="text-zinc-500 text-xs">Revoked Date</p>
                      <p className="font-medium text-zinc-300 mt-1">
                        {mounted ? format(new Date(admin.revokedAt), 'PPP') : '—'}
                      </p>
                    </div>
                  </>
                )}
              </CardContent>
            </Card>
          </div>
        </div>
      </div>
    </div>
  );
}
