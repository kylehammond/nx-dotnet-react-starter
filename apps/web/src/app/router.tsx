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
import { ItemsPage } from '../features/items/ItemsPage';
import { WeatherPage } from '../features/weather/WeatherPage';
import { loadSession, useSession } from '../shared/api/session';
import { AppLayout } from './AppLayout';
import { NotFoundPage } from './NotFoundPage';
import { PageError } from './PageError';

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
    if (await loadSession(context.queryClient)) throw redirect({ to: '/weather' });
  },
  component: function Login() {
    return <LoginPage {...loginRoute.useSearch()} />;
  },
});

/** Signing in leads to the weather page unless told otherwise. */
const loginFor = (path: string) =>
  ({ to: '/login', search: path === '/weather' ? {} : { next: path } }) as const;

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

const weatherRoute = createRoute({ getParentRoute: () => signedInRoute, path: '/weather', component: WeatherPage });
const itemsRoute = createRoute({ getParentRoute: () => signedInRoute, path: '/shopping-list', component: ItemsPage });
const accountRoute = createRoute({ getParentRoute: () => signedInRoute, path: '/account', component: AccountPage });

const routeTree = rootRoute.addChildren([homeRoute, loginRoute, signedInRoute.addChildren([weatherRoute, itemsRoute, accountRoute])]);

export const createAppRouter = (queryClient: QueryClient, history?: RouterHistory) =>
  createRouter({
    routeTree,
    history,
    context: { queryClient },
    defaultNotFoundComponent: NotFoundPage,
    defaultErrorComponent: PageError,
  });

declare module '@tanstack/react-router' {
  interface Register {
    router: ReturnType<typeof createAppRouter>;
  }
}
