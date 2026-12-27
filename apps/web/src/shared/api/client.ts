import { createApiClient } from '@app/api-client';
import createQueryHooks from 'openapi-react-query';
import { getToken, setToken } from './session';

export const api = createApiClient({
  baseUrl: `${window.location.origin}/api`,
  getToken,
  fetch: (request) => globalThis.fetch(request),
});

api.use({
  async onResponse({ request, response }) {
    if (response.ok) return;

    // The token expired or was rejected.
    if (response.status === 401 && request.headers.has('Authorization')) setToken(null);

    // openapi-react-query treats an error without a body as a success, so give it one.
    if (await response.clone().text()) return;
    return Response.json(
      { statusCode: response.status, message: 'Something went wrong. Try again in a moment.', errors: {} },
      { status: response.status },
    );
  },
});

/** Typed TanStack Query hooks, e.g. `$api.useQuery('get', '/health')`. */
export const $api = createQueryHooks(api);
