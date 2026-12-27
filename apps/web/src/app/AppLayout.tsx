import { AppShell, Group, Title } from '@mantine/core';
import { Outlet, useLocation } from '@tanstack/react-router';
import { HealthStatus } from '../features/health/HealthStatus';
import { useIsSignedIn } from '../shared/api/session';
import { NavBarLink } from '../shared/ui/links';

export function AppLayout() {
  const { pathname } = useLocation();
  const isSignedIn = useIsSignedIn();

  return (
    <AppShell header={{ height: 56 }} navbar={{ width: 220, breakpoint: 'sm' }} padding="md">
      <AppShell.Header>
        <Group h="100%" px="md" justify="space-between">
          <Title order={3}>Claude Code Test</Title>
          <HealthStatus />
        </Group>
      </AppShell.Header>
      <AppShell.Navbar p="xs">
        <NavBarLink to="/" label="Home" active={pathname === '/'} />
        {isSignedIn ? (
          <NavBarLink to="/account" label="Account" active={pathname === '/account'} />
        ) : (
          <>
            <NavBarLink to="/login" label="Sign in" active={pathname === '/login'} />
            <NavBarLink to="/register" label="Register" active={pathname === '/register'} />
          </>
        )}
      </AppShell.Navbar>
      <AppShell.Main>
        <Outlet />
      </AppShell.Main>
    </AppShell>
  );
}
