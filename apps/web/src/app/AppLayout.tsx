import { AppShell, Burger, Group, Title } from '@mantine/core';
import { useDisclosure } from '@mantine/hooks';
import { Outlet, useLocation } from '@tanstack/react-router';
import { HealthStatus } from '../features/health/HealthStatus';
import { useSession } from '../shared/api/session';
import { NavBarLink } from '../shared/ui/links';

export function AppLayout() {
  const { pathname } = useLocation();
  const session = useSession();
  // Only matters on small screens; the menu is always there on wide ones.
  const [menuOpen, menu] = useDisclosure();

  return (
    <AppShell
      header={{ height: 56 }}
      navbar={{ width: 220, breakpoint: 'sm', collapsed: { mobile: !menuOpen } }}
      padding="md"
    >
      <AppShell.Header>
        <Group h="100%" px="md" justify="space-between" wrap="nowrap">
          <Group gap="xs" wrap="nowrap" miw={0}>
            <Burger
              opened={menuOpen}
              onClick={menu.toggle}
              hiddenFrom="sm"
              size="sm"
              aria-label="Menu"
              aria-expanded={menuOpen}
            />
            <Title order={1} size="h4" lineClamp={1}>
              .NET + React Starter
            </Title>
          </Group>
          <HealthStatus />
        </Group>
      </AppShell.Header>
      <AppShell.Navbar p="xs" onClick={menu.close}>
        <NavBarLink to="/" label="Home" active={pathname === '/'} />
        {session ? (
          <>
            <NavBarLink to="/weather" label="Weather" active={pathname === '/weather'} />
            <NavBarLink to="/shopping-list" label="Shopping list" active={pathname === '/shopping-list'} />
            <NavBarLink to="/account" label="Account" active={pathname === '/account'} />
          </>
        ) : (
          <NavBarLink to="/login" label="Sign in" active={pathname === '/login'} />
        )}
      </AppShell.Navbar>
      <AppShell.Main>
        <Outlet />
      </AppShell.Main>
    </AppShell>
  );
}
