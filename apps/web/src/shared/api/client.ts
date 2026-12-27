import { createApiClient } from '@app/api-client';
import createQueryHooks from 'openapi-react-query';
import type { ApiError } from './errors';

export const api = createApiClient({
  baseUrl: `${window.location.origin}/api`,
  fetch: (request) => globalThis.fetch(request),
});

api.use({
  async onResponse({ response }) {
    // openapi-react-query treats an error without a body as a success, so give it one.
    if (response.ok || (await response.clone().text())) return;
    const error: ApiError = {
      statusCode: response.status,
      message: 'Something went wrong. Try again in a moment.',
    };
    return Response.json(error, { status: response.status });
  },
});

/** Typed TanStack Query hooks, e.g. `$api.useQuery('get', '/health')`. */
export const $api = createQueryHooks(api);
