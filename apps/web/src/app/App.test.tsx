import { createMemoryHistory } from '@tanstack/react-router';
import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { stubApi } from '../shared/test/api';
import { App } from './App';
import { createQueryClient } from './queryClient';

const health = { 'GET /health': { body: { status: 'ok' } } };
const signedOut = { ...health, 'GET /auth/me': { status: 401 } };
const signedIn = {
  ...health,
  'GET /auth/me': { body: { id: '1', login: 'octocat' } },
  'GET /weather/places': { body: [] },
  'GET /account/activity': { body: [{ at: '2026-12-27T12:00:00Z', action: 'SignedIn' }] },
  'POST /auth/logout': { status: 204 },
  'POST /auth/logout-everywhere': { status: 204 },
};

function renderAt(path: string) {
  const history = createMemoryHistory({ initialEntries: [path] });
  render(<App queryClient={createQueryClient()} history={history} />);
  return history;
}

afterEach(() => {
  vi.unstubAllGlobals();
});

it('shows the home page and a connected API', async () => {
  stubApi(signedOut);
  renderAt('/');
  expect(await screen.findByRole('heading', { name: 'Welcome' })).toBeInTheDocument();
  expect(await screen.findByText('API: connected')).toBeInTheDocument();
});

it('shows when the API is down, even if the error has no body', async () => {
  stubApi({});
  renderAt('/');
  expect(await screen.findByText('API: not connected')).toBeInTheDocument();
});

it('sends signed-out visitors from the account page to sign in', async () => {
  stubApi(signedOut);
  const history = renderAt('/account');
  expect(await screen.findByRole('link', { name: 'Sign in with GitHub' })).toHaveAttribute(
    'href',
    '/api/auth/login?next=%2Faccount',
  );
  expect(history.location.pathname).toBe('/login');
});

it('explains a sign-in that was cancelled', async () => {
  stubApi(signedOut);
  renderAt('/login?problem=cancelled');
  expect(await screen.findByRole('alert')).toHaveTextContent('You cancelled');
});

it('sends signed-in visitors from sign in to the weather', async () => {
  stubApi(signedIn);
  renderAt('/login');
  expect(await screen.findByRole('heading', { name: 'Weather' })).toBeInTheDocument();
});

it('comes back to the page someone wanted', async () => {
  stubApi(signedOut);
  renderAt('/login?next=/some/page');
  expect(await screen.findByRole('link', { name: 'Sign in with GitHub' })).toHaveAttribute(
    'href',
    '/api/auth/login?next=%2Fsome%2Fpage',
  );
});

it('greets signed-in visitors on the home page', async () => {
  stubApi(signedIn);
  renderAt('/');
  expect(await screen.findByText(/Welcome back, octocat/)).toBeInTheDocument();
  expect(screen.queryByText(/Sign in with GitHub/)).not.toBeInTheDocument();
});

it('goes to sign in when an action finds the session has ended', async () => {
  stubApi(signedIn);
  const history = renderAt('/account');
  const button = await screen.findByRole('button', { name: 'Sign out everywhere' });
  stubApi({ ...signedOut, 'POST /auth/logout-everywhere': { status: 401 } });
  await userEvent.click(button);
  expect(await screen.findByRole('link', { name: 'Sign in with GitHub' })).toBeInTheDocument();
  expect(history.location.pathname).toBe('/login');
});

it('notices a session that ended elsewhere when opening a page', async () => {
  stubApi(signedIn);
  const history = renderAt('/');
  const account = await screen.findByRole('link', { name: 'Account' });
  stubApi(signedOut);
  await userEvent.click(account);
  await waitFor(() => expect(history.location.pathname).toBe('/login'));
});

it('searches for a place, saves it, shows its forecast and removes it', async () => {
  const place = { name: 'Oslo', region: 'Oslo', country: 'Norway' };
  const replies: Parameters<typeof stubApi>[0] = {
    ...signedIn,
    'GET /weather/search': { body: [{ ...place, latitude: 59.91, longitude: 10.75 }] },
    'POST /weather/places': { body: { id: 'a', ...place } },
    'DELETE /weather/places/a': { status: 204 },
    'GET /weather/places/a/forecast': {
      body: { temperature: 4, conditions: 'Drizzle', days: [{ date: '2026-12-27', conditions: 'Rain', low: 3, high: 8 }] },
    },
  };
  stubApi(replies);
  renderAt('/weather');
  expect(await screen.findByText(/haven't saved any places/)).toBeInTheDocument();

  await userEvent.type(screen.getByLabelText('Find a place'), 'oslo{Enter}');
  const save = await screen.findByRole('button', { name: 'Save Oslo, Norway' });
  replies['GET /weather/places'] = { body: [{ id: 'a', ...place }] };
  await userEvent.click(save);
  const card = await screen.findByRole('region', { name: 'Oslo, Norway' });
  expect(await within(card).findByText(/^Now .*drizzle$/)).toBeInTheDocument();
  expect(screen.queryByRole('button', { name: 'Save Oslo, Norway' })).not.toBeInTheDocument();

  replies['GET /weather/places'] = { body: [] };
  await userEvent.click(within(card).getByRole('button', { name: 'Remove Oslo, Norway' }));
  expect(await screen.findByText(/haven't saved any places/)).toBeInTheDocument();
});

it('shows why the forecast is missing, and keeps the rest of the page', async () => {
  stubApi({
    ...signedIn,
    'GET /weather/places': { body: [{ id: 'a', name: 'Oslo' }] },
    'GET /weather/places/a/forecast': { status: 404, body: { errors: [{ reason: 'Gone.' }] } },
  });
  renderAt('/weather');
  expect(await screen.findByText('Gone.')).toBeInTheDocument();
  expect(screen.getByRole('button', { name: 'Remove Oslo' })).toBeInTheDocument();
});

it.each(['Sign out', 'Sign out everywhere'])('signs out with "%s"', async (button) => {
  stubApi(signedIn);
  const history = renderAt('/account');
  await userEvent.click(await screen.findByRole('button', { name: button }));
  await waitFor(() => expect(history.location.pathname).toBe('/'));
  expect(await screen.findByRole('link', { name: 'Sign in with GitHub' })).toBeInTheDocument();
});

it('shows recent activity', async () => {
  stubApi(signedIn);
  renderAt('/account');
  const table = await screen.findByRole('table', { name: 'Recent activity' });
  expect(within(table).getByText('Signed in')).toBeInTheDocument();
});

it('deletes the account only after asking', async () => {
  stubApi({ ...signedIn, 'DELETE /account': { status: 500 } });
  const history = renderAt('/account');
  await userEvent.click(await screen.findByRole('button', { name: 'Delete account' }));
  await userEvent.click(await screen.findByRole('button', { name: 'Keep it' }));
  await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument());

  await userEvent.click(screen.getByRole('button', { name: 'Delete account' }));
  await userEvent.click(await screen.findByRole('button', { name: 'Delete it' }));
  expect(await screen.findByText(/Something went wrong/)).toBeInTheDocument();

  stubApi({ ...signedOut, 'DELETE /account': { status: 204 } });
  await userEvent.click(screen.getByRole('button', { name: 'Delete it' }));
  await waitFor(() => expect(history.location.pathname).toBe('/'));
  expect(await screen.findByRole('link', { name: 'Sign in with GitHub' })).toBeInTheDocument();
});

it('stays signed in and says so when signing out fails', async () => {
  stubApi({ ...signedIn, 'POST /auth/logout': { status: 500, body: { title: 'An error occurred', status: 500, traceId: 'abc123' } } });
  renderAt('/account');
  await userEvent.click(await screen.findByRole('button', { name: 'Sign out' }));
  expect(await screen.findByText(/Something went wrong/)).toBeInTheDocument();
  expect(screen.getByText('Reference: abc123')).toBeInTheDocument();
  expect(screen.getByText('Signed in as octocat')).toBeInTheDocument();
});
