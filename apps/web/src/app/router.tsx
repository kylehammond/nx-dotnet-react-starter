import { Alert } from '@mantine/core';
import type { QueryClient } from '@tanstack/react-query';
import {
  createRootRouteWithContext,
  createRoute,
  createRouter,
  Navigate,
  Outlet,
  redirect,
  type RouterHistory,
  useRouterState,
} from '@tanstack/react-router';
import { AccountPage } from '../features/account/AccountPage';
import { isLoginProblem, LoginPage, type LoginProblem } from '../features/auth/LoginPage';
import { HomePage } from '../features/home/HomePage';
import { toApiError } from '../shared/api/errors';
import { loadSession, useSession } from '../shared/api/session';
import { AppLayout } from './AppLayout';
import { NotFoundPage } from './NotFoundPage';

interface RouterContext {
  queryClient: QueryClient;
}

const rootRoute = createRootRouteWithContext<RouterContext>()({ component: AppLayout });

const homeRoute = createRoute({ getParentRoute: () => rootRoute, path: '/', component: HomePage });

const loginRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/login',
  // The API adds `problem` when signing in didn't work. `next` is the page to go to afterwards.
  validateSearch: (search): { problem?: LoginProblem; next?: string } => ({
    ...(isLoginProblem(search.problem) && { problem: search.problem }),
    ...(typeof search.next === 'string' && { next: search.next }),
  }),
  beforeLoad: async ({ context }) => {
    if (await loadSession(context.queryClient)) throw redirect({ to: '/account' });
  },
  component: function Login() {
    return <LoginPage {...loginRoute.useSearch()} />;
  },
});

/** Signing in leads to the account page unless told otherwise. */
const loginFor = (path: string) =>
  ({ to: '/login', search: path === '/account' ? {} : { next: path } }) as const;

/** Parent of every page that needs someone signed in. */
const signedInRoute = createRoute({
  getParentRoute: () => rootRoute,
  id: 'signed-in',
  beforeLoad: async ({ context, location }) => {
    if (!(await loadSession(context.queryClient))) throw redirect(loginFor(location.pathname));
  },
  component: function SignedIn() {
    // The page being left, not the login page we may already be on the way to.
    const pathname = useRouterState({ select: (s) => s.resolvedLocation?.pathname ?? s.location.pathname });
    // They signed out, or the session ended while the page was open.
    return useSession() ? <Outlet /> : <Navigate {...loginFor(pathname)} />;
  },
});

const accountRoute = createRoute({ getParentRoute: () => signedInRoute, path: '/account', component: AccountPage });

const routeTree = rootRoute.addChildren([homeRoute, loginRoute, signedInRoute.addChildren([accountRoute])]);

export const createAppRouter = (queryClient: QueryClient, history?: RouterHistory) =>
  createRouter({
    routeTree,
    history,
    context: { queryClient },
    defaultNotFoundComponent: NotFoundPage,
    defaultErrorComponent: ({ error }) => <Alert color="red">{toApiError(error).message}</Alert>,
  });

declare module '@tanstack/react-router' {
  interface Register {
    router: ReturnType<typeof createAppRouter>;
  }
}
