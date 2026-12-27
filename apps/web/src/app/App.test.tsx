import { createMemoryHistory } from '@tanstack/react-router';
import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { stubApi } from '../shared/test/api';
import { App } from './App';
import { createQueryClient } from './queryClient';

const health = { 'GET /health': { body: { status: 'ok' } } };
const signedOut = { ...health, 'GET /auth/me': { status: 401 } };
const signedIn = {
  ...health,
  'GET /auth/me': { body: { id: '1', login: 'octocat' } },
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
  expect(await screen.findByRole('link', { name: 'Sign in with GitHub' })).toHaveAttribute('href', '/api/auth/login');
  expect(history.location.pathname).toBe('/login');
});

it('explains a sign-in that did not finish', async () => {
  stubApi(signedOut);
  renderAt('/login?failed=true');
  expect(await screen.findByRole('alert')).toHaveTextContent("Signing in with GitHub didn't finish");
});

it('sends signed-in visitors from sign in to their account', async () => {
  stubApi(signedIn);
  renderAt('/login');
  expect(await screen.findByText('Signed in as octocat')).toBeInTheDocument();
});

it.each(['Sign out', 'Sign out everywhere'])('signs out with "%s"', async (button) => {
  stubApi(signedIn);
  const history = renderAt('/account');
  await userEvent.click(await screen.findByRole('button', { name: button }));
  expect(await screen.findByRole('heading', { name: 'Sign in' })).toBeInTheDocument();
  expect(history.location.pathname).toBe('/login');
});

it('stays signed in and says so when signing out fails', async () => {
  stubApi({ ...signedIn, 'POST /auth/logout': { status: 500, body: { title: 'An error occurred', status: 500 } } });
  renderAt('/account');
  await userEvent.click(await screen.findByRole('button', { name: 'Sign out' }));
  expect(await screen.findByText(/Something went wrong/)).toBeInTheDocument();
  expect(screen.getByText('Signed in as octocat')).toBeInTheDocument();
});
