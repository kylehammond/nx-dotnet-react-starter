import { createApiClient } from '@starter/api-client';
import createQueryHooks from 'openapi-react-query';
import { isApiError, type ApiError } from './errors';

export const api = createApiClient({
  baseUrl: `${window.location.origin}/api`,
  fetch: (request) => globalThis.fetch(request),
});

api.use({
  async onResponse({ response }) {
    // Errors arrive with our own shape, a standard "problem", or no body at all, which openapi-react-query
    // would treat as a success. Give them all one shape.
    if (response.ok) return;
    const body: unknown = await response.clone().json().catch(() => null);
    if (isApiError(body)) return;
    const error: ApiError = {
      statusCode: response.status,
      message: 'Something went wrong. Try again in a moment.',
    };
    return Response.json(error, { status: response.status });
  },
});

/** Typed TanStack Query hooks, e.g. `$api.useQuery('get', '/health')`. */
export const $api = createQueryHooks(api);
