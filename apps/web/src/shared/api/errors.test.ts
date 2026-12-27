import { stubApi } from '../test/api';
import { api } from './client';
import { reportError } from './reportError';

afterEach(() => {
  vi.unstubAllGlobals();
});

it('shows what was wrong with the input', async () => {
  stubApi({ 'GET /health': { status: 400, body: { traceId: 't', errors: [{ reason: 'Too long.' }] } } });
  expect((await api.GET('/health')).error).toEqual({ statusCode: 400, message: 'Too long.' });
});

it('gives our own mistakes a reference', async () => {
  stubApi({ 'GET /health': { status: 500, body: { traceId: 'abc123' } } });
  expect((await api.GET('/health')).error).toMatchObject({ statusCode: 500, reference: 'abc123' });
});

it('says when the API is out of reach', async () => {
  vi.stubGlobal('fetch', () => Promise.reject(new TypeError('Failed to fetch')));
  expect((await api.GET('/health')).error).toMatchObject({ statusCode: 0 });
});

it('reports a page error once, and never an API error', () => {
  const fetch = vi.fn(async () => new Response(null, { status: 204 }));
  vi.stubGlobal('fetch', fetch);
  reportError({ statusCode: 500, message: 'logged by the API already' });
  expect(fetch).not.toHaveBeenCalled();
  reportError(new Error('broken page'));
  reportError(new Error('broken page'));
  return vi.waitFor(() => expect(fetch).toHaveBeenCalledTimes(1));
});
