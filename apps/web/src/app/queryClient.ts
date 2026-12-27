import { MutationCache, QueryCache, QueryClient } from '@tanstack/react-query';
import { toApiError } from '../shared/api/errors';
import { sessionQuery } from '../shared/api/session';

export function createQueryClient() {
  // Any call can find out that the session has ended. Pages that need one then go to the login page.
  const onError = (error: unknown) => {
    if (toApiError(error).statusCode === 401) client.setQueryData(sessionQuery.queryKey, null);
  };
  const client: QueryClient = new QueryClient({
    queryCache: new QueryCache({ onError }),
    mutationCache: new MutationCache({ onError }),
    defaultOptions: {
      queries: {
        // Retrying won't fix a 4xx.
        retry: (failures, error) => {
          const { statusCode } = toApiError(error);
          return failures < 2 && !(statusCode >= 400 && statusCode < 500);
        },
      },
    },
  });
  return client;
}
