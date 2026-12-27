import { MantineProvider } from '@mantine/core';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { useState, type ReactNode } from 'react';
import { toErrorResponse } from '../shared/api/errors';

const createQueryClient = () =>
  new QueryClient({
    defaultOptions: {
      queries: {
        // Retrying won't fix a 4xx.
        retry: (failures, error) => {
          const { statusCode } = toErrorResponse(error);
          return failures < 2 && !(statusCode >= 400 && statusCode < 500);
        },
      },
    },
  });

export function Providers({ children }: { children: ReactNode }) {
  const [queryClient] = useState(createQueryClient);
  return (
    <QueryClientProvider client={queryClient}>
      <MantineProvider>{children}</MantineProvider>
    </QueryClientProvider>
  );
}
