import { MantineProvider } from '@mantine/core';
import {
  createMemoryHistory,
  createRootRoute,
  createRoute,
  createRouter,
  Outlet,
  RouterProvider,
} from '@tanstack/react-router';
import { render, screen } from '@testing-library/react';
import { ErrorBoundary } from './ErrorBoundary';
import { PageError } from './PageError';

const Broken = (): never => {
  throw new Error('bug');
};

beforeEach(() => {
  vi.spyOn(console, 'error').mockImplementation(() => {});
});
afterEach(() => {
  vi.restoreAllMocks();
});

it('keeps the menu when a page crashes, and does not blame the API', async () => {
  const root = createRootRoute({ component: () => <><nav>Menu</nav><Outlet /></> });
  const page = createRoute({ getParentRoute: () => root, path: '/', component: Broken });
  const router = createRouter({
    routeTree: root.addChildren([page]),
    history: createMemoryHistory(),
    defaultErrorComponent: PageError,
  });
  render(<MantineProvider><RouterProvider router={router as never} /></MantineProvider>);

  expect(await screen.findByText('Something went wrong on this page.')).toBeInTheDocument();
  expect(screen.getByRole('button', { name: 'Try again' })).toBeInTheDocument();
  expect(screen.getByText('Menu')).toBeInTheDocument();
});

it('offers a reload when the whole app crashes', () => {
  render(<ErrorBoundary><Broken /></ErrorBoundary>);
  expect(screen.getByRole('button', { name: 'Reload' })).toBeInTheDocument();
});
