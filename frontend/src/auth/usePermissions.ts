import { useMemo } from 'react';
import { useAuth } from './AuthContext';
import type { UserRole } from '../api/types';

// Role hierarchy mirrors backend/TaskFlow.Api/Auth/AuthPolicies.cs. This drives which controls the
// UI shows; the server enforces the same rules independently (UI hiding is never the only guard).
const RANK: Record<UserRole, number> = { Viewer: 0, Member: 1, Manager: 2, Admin: 3 };

export interface Permissions {
  role: UserRole | null;
  /** Member and above: create/update/move tasks and add comments. */
  canWriteTasks: boolean;
  /** Manager and above: create/update/delete projects. */
  canManageProjects: boolean;
  /** Manager and above: view the analytics dashboard. */
  canViewAnalytics: boolean;
  isAdmin: boolean;
}

export function usePermissions(): Permissions {
  const { user } = useAuth();
  return useMemo<Permissions>(() => {
    const role = user?.role ?? null;
    const rank = role ? RANK[role] : -1;
    return {
      role,
      canWriteTasks: rank >= RANK.Member,
      canManageProjects: rank >= RANK.Manager,
      canViewAnalytics: rank >= RANK.Manager,
      isAdmin: rank >= RANK.Admin,
    };
  }, [user]);
}
