import { QueryClient } from '@tanstack/react-query';
import { toApiError } from '../shared/api/errors';

export const createQueryClient = () =>
  new QueryClient({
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
