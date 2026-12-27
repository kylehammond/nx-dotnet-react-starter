import { queryOptions, useQuery } from '@tanstack/react-query';
import { api } from './client';

/** Who is signed in, or null. The session itself is a cookie that only the API can read. */
export const sessionQuery = queryOptions({
  queryKey: ['session'],
  queryFn: async ({ signal }) => {
    const { data, error, response } = await api.GET('/auth/me', { signal });
    if (response.status === 401) return null;
    if (!data) throw error;
    return data;
  },
  staleTime: 60_000,
});

export const useSession = () => useQuery(sessionQuery).data ?? null;
