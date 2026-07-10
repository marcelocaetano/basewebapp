'use client';

import { useEffect, useState, useMemo } from 'react';
import { useRouter } from 'next/navigation';
import Link from 'next/link';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Textarea } from '@/components/ui/textarea';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs';
import { Badge } from '@/components/ui/badge';
import { usePlatformAdminsStore } from '@/store/platform-admins-store';
import { useUserAccountsStore } from '@/store/user-accounts-store';
import { useAuthStore } from '@/store/auth-store';
import { toast } from 'sonner';
import { ArrowLeft, Search, UserPlus, UserCheck } from 'lucide-react';

export default function NewPlatformAdminPage() {
  const router = useRouter();
  const initializeAuth = useAuthStore((state) => state.initialize);
  const isPlatformAdmin = useAuthStore((state) => state.isPlatformAdmin);
  const [authChecked, setAuthChecked] = useState(false);
  const [initialFetchStarted, setInitialFetchStarted] = useState(false);

  useEffect(() => {
    if (authChecked && isPlatformAdmin) {
      setInitialFetchStarted(true);
    }
  }, [authChecked, isPlatformAdmin]);

  const grant = usePlatformAdminsStore((state) => state.grant);
  const isAdminSubmitting = usePlatformAdminsStore((state) => state.isLoading);
  const adminError = usePlatformAdminsStore((state) => state.error);

  const users = useUserAccountsStore((state) => state.users);
  const isUsersLoading = useUserAccountsStore((state) => state.isLoading);
  const usersError = useUserAccountsStore((state) => state.error);
  const fetchUsers = useUserAccountsStore((state) => state.fetchUsers);

  // New user form (disabled / disclaimer)
  const [newFirstName, setNewFirstName] = useState('');
  const [newLastName, setNewLastName] = useState('');
  const [newUsername, setNewUsername] = useState('');
  const [newEmail, setNewEmail] = useState('');
  const [newPhone, setNewPhone] = useState('');
  const [newNotes, setNewNotes] = useState('');

  // Existing user form
  const [search, setSearch] = useState('');
  const [selectedUserId, setSelectedUserId] = useState<string | null>(null);
  const [existingNotes, setExistingNotes] = useState('');
  const [existingSubmitting, setExistingSubmitting] = useState(false);

  useEffect(() => {
    initializeAuth();
    setAuthChecked(true);
  }, [initializeAuth]);

  useEffect(() => {
    if (authChecked) {
      if (!isPlatformAdmin) {
        router.push('/');
      } else {
        fetchUsers();
      }
    }
  }, [authChecked, isPlatformAdmin, router, fetchUsers]);

  const filteredUsers = useMemo(() => {
    const q = search.toLowerCase();
    return users.filter((u) => {
      if (!q) return true;
      const fullName = `${u.firstName || ''} ${u.lastName || ''}`.toLowerCase();
      return (
        u.email.toLowerCase().includes(q) ||
        u.username.toLowerCase().includes(q) ||
        fullName.includes(q)
      );
    });
  }, [users, search]);

  const handleNewUserSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    toast.error('Creating brand new users is not supported by the platform backend. Please use the Existing User tab to promote a user.');
  };

  const handleExistingUserSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!selectedUserId) return;

    setExistingSubmitting(true);
    try {
      await grant(selectedUserId, existingNotes.trim() || null);
      toast.success('Platform admin access granted successfully');
      router.push('/platform/admins');
    } catch (err: any) {
      toast.error(err.message || 'Failed to grant platform admin access');
      setExistingSubmitting(false);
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
      <div className="mx-auto max-w-3xl space-y-6">
        <div className="flex items-center gap-4">
          <Button variant="ghost" size="icon" asChild className="hover:bg-zinc-800 hover:text-zinc-200 text-zinc-400 transition-colors">
            <Link href="/platform/admins">
              <ArrowLeft className="h-4 w-4" />
            </Link>
          </Button>
          <div>
            <h2 className="text-2xl font-bold tracking-tight">Add Platform Admin</h2>
            <p className="text-muted-foreground text-sm">Grant platform-wide administrator access</p>
          </div>
        </div>

        {adminError && (
          <div className="rounded-lg bg-red-950/30 border border-red-800/50 p-4 text-red-400 text-sm">
            {adminError}
          </div>
        )}

        <Tabs defaultValue="existing-user" className="w-full">
          <TabsList className="bg-zinc-900 border border-zinc-800 p-1 rounded-xl">
            <TabsTrigger value="existing-user" className="flex items-center gap-2 rounded-lg data-[state=active]:bg-zinc-800 data-[state=active]:text-zinc-100">
              <UserCheck className="h-4 w-4 text-violet-400" />
              Existing User
            </TabsTrigger>
            <TabsTrigger value="new-user" className="flex items-center gap-2 rounded-lg data-[state=active]:bg-zinc-800 data-[state=active]:text-zinc-100">
              <UserPlus className="h-4 w-4 text-violet-400" />
              New User
            </TabsTrigger>
          </TabsList>

          {/* Tab 1: Promote Existing User */}
          <TabsContent value="existing-user" className="mt-4 focus-visible:outline-none">
            <Card className="bg-zinc-900/40 backdrop-blur-md border border-zinc-800/80 rounded-2xl shadow-2xl">
              <CardHeader>
                <CardTitle className="text-lg font-semibold text-zinc-200">Promote Existing User</CardTitle>
                <CardDescription className="text-zinc-400">
                  Grant platform admin access to an existing user account.
                </CardDescription>
              </CardHeader>
              <CardContent>
                <form onSubmit={handleExistingUserSubmit} className="space-y-4">
                  <div className="space-y-2">
                    <Label htmlFor="search" className="text-zinc-400 text-xs font-semibold">Search Users</Label>
                    <div className="relative">
                      <Search className="absolute left-3 top-1/2 -translate-y-1/2 h-4 w-4 text-zinc-500" />
                      <Input
                        id="search"
                        value={search}
                        onChange={(e) => setSearch(e.target.value)}
                        placeholder="Search by email, username, or name..."
                        className="pl-9 bg-zinc-950/60 border-zinc-800 text-zinc-200 focus-visible:ring-violet-500"
                      />
                    </div>
                  </div>

                  <div className="border border-zinc-800/80 rounded-xl divide-y divide-zinc-800 max-h-64 overflow-y-auto bg-zinc-950/40">
                    {(isUsersLoading || !initialFetchStarted) && users.length === 0 ? (
                      <p className="py-6 text-center text-sm text-zinc-500 animate-pulse">
                        Loading users list...
                      </p>
                    ) : filteredUsers.length === 0 ? (
                      <p className="py-6 text-center text-sm text-zinc-500">
                        {search ? 'No matching users found.' : 'No eligible users available.'}
                      </p>
                    ) : (
                      filteredUsers.map((u) => {
                        const displayName = [u.firstName, u.lastName].filter(Boolean).join(' ') || u.username;
                        const isSelected = selectedUserId === u.id;

                        return (
                          <button
                            key={u.id}
                            type="button"
                            onClick={() => setSelectedUserId(isSelected ? null : u.id)}
                            className={`w-full flex items-center justify-between px-4 py-3 text-left hover:bg-zinc-800/40 transition-colors ${
                              isSelected ? 'bg-zinc-800/70' : ''
                            }`}
                          >
                            <div>
                              <p className="text-sm font-semibold text-zinc-200">{displayName}</p>
                              <p className="text-xs text-zinc-500 mt-0.5">{u.email} ({u.username})</p>
                            </div>
                            {isSelected && (
                              <Badge className="ml-2 shrink-0 bg-violet-600 text-white hover:bg-violet-600">
                                Selected
                              </Badge>
                            )}
                          </button>
                        );
                      })
                    )}
                  </div>

                  <div className="space-y-2">
                    <Label htmlFor="existingNotes" className="text-zinc-400 text-xs font-semibold">Notes</Label>
                    <Textarea
                      id="existingNotes"
                      value={existingNotes}
                      onChange={(e) => setExistingNotes(e.target.value)}
                      placeholder="Reason for granting admin access (optional)"
                      rows={3}
                      className="bg-zinc-950/60 border-zinc-800 text-zinc-200 focus-visible:ring-violet-500"
                    />
                  </div>

                  <div className="flex justify-end gap-2 pt-2">
                    <Button variant="outline" type="button" asChild className="bg-zinc-900 border-zinc-800 text-zinc-400 hover:bg-zinc-800 hover:text-zinc-200">
                      <Link href="/platform/admins">Cancel</Link>
                    </Button>
                    <Button
                      type="submit"
                      disabled={!selectedUserId || existingSubmitting || isAdminSubmitting}
                      className="bg-gradient-to-r from-violet-600 to-indigo-600 hover:from-violet-500 hover:to-indigo-500 text-white font-semibold shadow-[0_0_15px_rgba(124,58,237,0.3)] hover:shadow-[0_0_20px_rgba(124,58,237,0.5)] transition-all duration-300"
                    >
                      {existingSubmitting ? 'Granting...' : 'Grant Admin Access'}
                    </Button>
                  </div>
                </form>
              </CardContent>
            </Card>
          </TabsContent>

          {/* Tab 2: Invite/Create New User */}
          <TabsContent value="new-user" className="mt-4 focus-visible:outline-none">
            <Card className="bg-zinc-900/40 backdrop-blur-md border border-zinc-800/80 rounded-2xl shadow-2xl">
              <CardHeader>
                <CardTitle className="text-lg font-semibold text-zinc-200">Create New User Account</CardTitle>
                <CardDescription className="text-zinc-400">
                  Create a brand new user account and immediately grant platform admin access.
                </CardDescription>
              </CardHeader>
              <CardContent className="space-y-4">
                {/* Warning Alert Banner */}
                <div className="rounded-xl border border-amber-800/40 bg-amber-950/20 p-4 text-amber-400 text-sm">
                  <strong>Notice:</strong> Creating/inviting new users directly is not supported by the platform API database yet. Please use the <strong>Existing User</strong> tab to promote a user instead.
                </div>

                <form onSubmit={handleNewUserSubmit} className="space-y-4 opacity-50 pointer-events-none">
                  <div className="grid gap-4 sm:grid-cols-2">
                    <div className="space-y-2">
                      <Label htmlFor="firstName">First Name</Label>
                      <Input
                        id="firstName"
                        value={newFirstName}
                        onChange={(e) => setNewFirstName(e.target.value)}
                        placeholder="Jane"
                        disabled
                      />
                    </div>
                    <div className="space-y-2">
                      <Label htmlFor="lastName">Last Name</Label>
                      <Input
                        id="lastName"
                        value={newLastName}
                        onChange={(e) => setNewLastName(e.target.value)}
                        placeholder="Smith"
                        disabled
                      />
                    </div>
                  </div>

                  <div className="grid gap-4 sm:grid-cols-2">
                    <div className="space-y-2">
                      <Label htmlFor="username">Username</Label>
                      <Input
                        id="username"
                        value={newUsername}
                        onChange={(e) => setNewUsername(e.target.value)}
                        placeholder="janesmith"
                        disabled
                      />
                    </div>
                    <div className="space-y-2">
                      <Label htmlFor="email">Email</Label>
                      <Input
                        id="email"
                        type="email"
                        value={newEmail}
                        onChange={(e) => setNewEmail(e.target.value)}
                        placeholder="jane@example.com"
                        disabled
                      />
                    </div>
                  </div>

                  <div className="space-y-2">
                    <Label htmlFor="phone">Phone</Label>
                    <Input
                      id="phone"
                      type="tel"
                      value={newPhone}
                      onChange={(e) => setNewPhone(e.target.value)}
                      placeholder="+1 (555) 000-0000"
                      disabled
                    />
                  </div>

                  <div className="space-y-2">
                    <Label htmlFor="newNotes">Notes</Label>
                    <Textarea
                      id="newNotes"
                      value={newNotes}
                      onChange={(e) => setNewNotes(e.target.value)}
                      placeholder="Reason for granting admin access (optional)"
                      rows={3}
                      disabled
                    />
                  </div>

                  <div className="flex justify-end gap-2 pt-2">
                    <Button variant="outline" type="button" asChild disabled className="bg-zinc-900 border-zinc-800 text-zinc-400">
                      <Link href="/platform/admins">Cancel</Link>
                    </Button>
                    <Button type="submit" disabled className="bg-violet-600 text-white font-semibold">
                      Create Platform Admin
                    </Button>
                  </div>
                </form>
              </CardContent>
            </Card>
          </TabsContent>
        </Tabs>
      </div>
    </div>
  );
}
