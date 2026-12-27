import { createRootRoute, createRoute, createRouter, redirect, type RouterHistory } from '@tanstack/react-router';
import { AccountPage } from '../features/account/AccountPage';
import { LoginPage } from '../features/auth/LoginPage';
import { RegisterPage } from '../features/auth/RegisterPage';
import { HomePage } from '../features/home/HomePage';
import { getToken } from '../shared/api/session';
import { AppLayout } from './AppLayout';

// Guards run again whenever the session changes (see App), so signing in or out also moves you to the right page.
const requireSignedIn = () => {
  if (!getToken()) throw redirect({ to: '/login' });
};
const requireSignedOut = () => {
  if (getToken()) throw redirect({ to: '/account' });
};

const rootRoute = createRootRoute({ component: AppLayout });

const routeTree = rootRoute.addChildren([
  createRoute({ getParentRoute: () => rootRoute, path: '/', component: HomePage }),
  createRoute({ getParentRoute: () => rootRoute, path: '/login', component: LoginPage, beforeLoad: requireSignedOut }),
  createRoute({
    getParentRoute: () => rootRoute,
    path: '/register',
    component: RegisterPage,
    beforeLoad: requireSignedOut,
  }),
  createRoute({
    getParentRoute: () => rootRoute,
    path: '/account',
    component: AccountPage,
    beforeLoad: requireSignedIn,
  }),
]);

export const createAppRouter = (history?: RouterHistory) => createRouter({ routeTree, history });

export type AppRouter = ReturnType<typeof createAppRouter>;

declare module '@tanstack/react-router' {
  interface Register {
    router: AppRouter;
  }
}
