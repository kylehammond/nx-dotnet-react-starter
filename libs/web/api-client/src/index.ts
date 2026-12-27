import createClient from 'openapi-fetch';
import type { components, paths } from './schema';

export type Schemas = components['schemas'];

export interface ApiClientOptions {
  baseUrl: string;
  fetch?: (request: Request) => Promise<Response>;
}

/** Signed-in calls need nothing extra: the browser sends the session cookie itself. */
export const createApiClient = (options: ApiClientOptions) => createClient<paths>(options);

export type ApiClient = ReturnType<typeof createApiClient>;
