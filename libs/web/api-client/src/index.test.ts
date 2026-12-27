import { expect, expectTypeOf, test } from 'vitest';
import { createApiClient, type Schemas } from './index';

function stubApi(status: number, body?: unknown, token?: string) {
  const requests: Request[] = [];
  const api = createApiClient({
    baseUrl: 'http://api.test',
    getToken: () => token,
    fetch: async (request) => {
      requests.push(request);
      return body === undefined ? new Response(null, { status }) : Response.json(body, { status });
    },
  });
  return { api, requests };
}

test('login posts the credentials and returns a typed token', async () => {
  const { api, requests } = stubApi(200, { token: 'jwt' });

  const { data } = await api.POST('/auth/login', { body: { email: 'a@example.com', password: 'password1' } });

  expect(data?.token).toBe('jwt');
  expect(requests[0].url).toBe('http://api.test/auth/login');
  expect(await requests[0].json()).toEqual({ email: 'a@example.com', password: 'password1' });
  expect(requests[0].headers.has('Authorization')).toBe(false);
  expectTypeOf<Schemas['LoginResponse']['token']>().toEqualTypeOf<string>();
});

test('sends the token as a bearer header', async () => {
  const { api, requests } = stubApi(200, { id: '1', email: 'a@example.com' }, 'jwt');

  await api.GET('/auth/me');

  expect(requests[0].headers.get('Authorization')).toBe('Bearer jwt');
});

test('a conflict comes back as a typed error', async () => {
  const { api } = stubApi(409, { statusCode: 409, message: 'Nope', errors: { email: ['Email is already registered.'] } });

  const { data, error } = await api.POST('/auth/register', { body: { email: 'a@example.com', password: 'password1' } });

  expect(data).toBeUndefined();
  expect(error?.errors.email).toEqual(['Email is already registered.']);
});
