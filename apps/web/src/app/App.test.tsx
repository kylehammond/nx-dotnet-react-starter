import { act, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { createMemoryHistory } from '@tanstack/react-router';
import { getToken, setToken } from '../shared/api/session';
import { stubApi } from '../shared/test/api';
import { renderWithProviders } from '../shared/test/render';
import { App } from './App';
import { createAppRouter } from './router';

const health = { 'GET /health': { body: { status: 'ok' } } };
const me = { 'GET /auth/me': { body: { id: '1', email: 'a@example.com' } } };
const login = { 'POST /auth/login': { body: { token: 'jwt' } } };

function renderAt(path: string) {
  const router = createAppRouter(createMemoryHistory({ initialEntries: [path] }));
  renderWithProviders(<App router={router} />);
  return router;
}

async function submit(button: string) {
  await userEvent.type(await screen.findByLabelText(/Email/), 'a@example.com');
  await userEvent.type(screen.getByLabelText(/Password/, { selector: 'input' }), 'password1');
  await userEvent.click(screen.getByRole('button', { name: button }));
}

afterEach(() => {
  act(() => setToken(null));
  vi.unstubAllGlobals();
});

it('shows the home page and a connected API', async () => {
  stubApi(health);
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
  stubApi(health);
  const router = renderAt('/account');
  expect(await screen.findByRole('heading', { name: 'Sign in' })).toBeInTheDocument();
  expect(router.state.location.pathname).toBe('/login');
});

it('signs in, shows the account, and signs out', async () => {
  stubApi({ ...health, ...login, ...me });
  const router = renderAt('/login');
  await submit('Sign in');

  expect(await screen.findByText('Signed in as a@example.com')).toBeInTheDocument();
  expect(router.state.location.pathname).toBe('/account');

  await userEvent.click(screen.getByRole('button', { name: 'Sign out' }));
  expect(await screen.findByRole('heading', { name: 'Sign in' })).toBeInTheDocument();
  expect(getToken()).toBeNull();
});

it('explains a wrong password', async () => {
  stubApi({ ...health, 'POST /auth/login': { status: 401 } });
  renderAt('/login');
  await submit('Sign in');
  expect(await screen.findByRole('alert')).toHaveTextContent('Wrong email or password.');
  expect(getToken()).toBeNull();
});

it('registers and goes straight to the account', async () => {
  stubApi({ ...health, ...login, ...me, 'POST /auth/register': { status: 201, body: { id: '1', email: 'a@example.com' } } });
  renderAt('/register');
  await submit('Register');
  expect(await screen.findByText('Signed in as a@example.com')).toBeInTheDocument();
});

it("shows the API's validation errors next to the field", async () => {
  const errors = { email: ['Email is already registered.'] };
  stubApi({ ...health, 'POST /auth/register': { status: 409, body: { statusCode: 409, message: 'Nope', errors } } });
  renderAt('/register');
  await submit('Register');
  expect(await screen.findByText('Email is already registered.')).toBeInTheDocument();
});

it('signs out when the API rejects the token', async () => {
  stubApi({ ...health, 'GET /auth/me': { status: 401 } });
  setToken('expired');
  renderAt('/account');
  expect(await screen.findByRole('heading', { name: 'Sign in' })).toBeInTheDocument();
  expect(getToken()).toBeNull();
});
