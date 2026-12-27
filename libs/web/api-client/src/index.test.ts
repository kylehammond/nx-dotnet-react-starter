import { expect, expectTypeOf, test } from 'vitest';
import { createApiClient, type Schemas } from './index';

test('calls the API and returns typed data', async () => {
  const requests: Request[] = [];
  const api = createApiClient({
    baseUrl: 'http://api.test',
    fetch: async (request) => {
      requests.push(request);
      return Response.json({ id: '1', login: 'octocat' });
    },
  });

  const { data } = await api.GET('/auth/me');

  expect(requests[0].url).toBe('http://api.test/auth/me');
  expect(data?.login).toBe('octocat');
  expectTypeOf(data).toEqualTypeOf<Schemas['MeResponse'] | undefined>();
});
