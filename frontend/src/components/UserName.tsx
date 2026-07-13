import { useUsers } from '../hooks/queries';

/**
 * Resolves a user id to a display name using the cached users directory (GET /api/users).
 * Falls back gracefully while loading or when the id is unknown.
 */
// eslint-disable-next-line react-refresh/only-export-components
export function useUserName(userId: string | null | undefined): string {
  const { data: users } = useUsers();
  if (!userId) return 'Unassigned';
  const match = users?.find((u) => u.id === userId);
  return match?.name ?? 'Unknown user';
}

export function UserName({ userId }: { userId: string | null | undefined }) {
  return <>{useUserName(userId)}</>;
}
