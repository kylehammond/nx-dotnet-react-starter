import { useQueryClient } from '@tanstack/react-query';
import { RouterProvider } from '@tanstack/react-router';
import { useEffect } from 'react';
import { $api } from '../shared/api/client';
import { subscribeToSession } from '../shared/api/session';
import type { AppRouter } from './router';

export function App({ router }: { router: AppRouter }) {
  const queryClient = useQueryClient();

  useEffect(
    () =>
      subscribeToSession(() => {
        // Never show one user's details to the next.
        queryClient.removeQueries({ queryKey: $api.queryOptions('get', '/auth/me').queryKey });
        void router.invalidate();
      }),
    [queryClient, router],
  );

  return <RouterProvider router={router} />;
}
