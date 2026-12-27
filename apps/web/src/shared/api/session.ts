import { queryOptions, useQuery, type QueryClient } from '@tanstack/react-query';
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
});

export const useSession = () => useQuery(sessionQuery).data ?? null;

/** For routes: answers at once with what we last knew, and checks again in the background. */
export const loadSession = (client: QueryClient) =>
  client.ensureQueryData({ ...sessionQuery, revalidateIfStale: true });
