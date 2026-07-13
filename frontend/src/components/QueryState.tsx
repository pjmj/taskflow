import { Alert, Box, Button, CircularProgress, Typography } from '@mui/material';
import type { UseQueryResult } from '@tanstack/react-query';
import type { ReactNode } from 'react';
import { errorMessage } from '../api/client';

interface QueryStateProps<T> {
  query: UseQueryResult<T>;
  /** Predicate deciding whether the (loaded) data counts as empty. */
  isEmpty?: (data: T) => boolean;
  emptyMessage?: string;
  children: (data: T) => ReactNode;
}

/**
 * Renders the four canonical states of a React Query result — loading, error, empty, and success —
 * so every data view in the app shows explicit system state (UX principle §1.2).
 */
export function QueryState<T>({
  query,
  isEmpty,
  emptyMessage = 'Nothing here yet.',
  children,
}: QueryStateProps<T>) {
  if (query.isLoading) {
    return (
      <Box sx={{ display: 'flex', justifyContent: 'center', py: 6 }}>
        <CircularProgress />
      </Box>
    );
  }

  if (query.isError) {
    return (
      <Alert
        severity="error"
        action={
          <Button color="inherit" size="small" onClick={() => query.refetch()}>
            Retry
          </Button>
        }
        sx={{ my: 2 }}
      >
        {errorMessage(query.error)}
      </Alert>
    );
  }

  const data = query.data as T;
  if (isEmpty?.(data)) {
    return (
      <Box sx={{ textAlign: 'center', py: 6, color: 'text.secondary' }}>
        <Typography>{emptyMessage}</Typography>
      </Box>
    );
  }

  return <>{children(data)}</>;
}
