import { createApiClient } from '@starter/api-client';
import createQueryHooks from 'openapi-react-query';
import { fromProblem, isApiError, unreachable } from './errors';

export const api = createApiClient({
  baseUrl: `${window.location.origin}/api`,
  fetch: (request) => globalThis.fetch(request),
});

api.use({
  // Give every failure one shape, even those without a body, which openapi-react-query would treat as a success.
  async onResponse({ response }) {
    if (response.ok) return;
    const body: unknown = await response.clone().json().catch(() => null);
    return Response.json(isApiError(body) ? body : fromProblem(response.status, body), { status: response.status });
  },
  onError({ request }) {
    if (!request.signal.aborted) return Response.json(unreachable, { status: 503 });
  },
});

/** Typed TanStack Query hooks, e.g. `$api.useQuery('get', '/health')`. */
export const $api = createQueryHooks(api);
