import { AppShell, Group, NavLink, Title } from '@mantine/core';
import { HealthStatus } from '../features/health/HealthStatus';
import { HomePage } from '../features/home/HomePage';

export function App() {
  return (
    <AppShell header={{ height: 56 }} navbar={{ width: 220, breakpoint: 'sm' }} padding="md">
      <AppShell.Header>
        <Group h="100%" px="md" justify="space-between">
          <Title order={3}>Claude Code Test</Title>
          <HealthStatus />
        </Group>
      </AppShell.Header>
      <AppShell.Navbar p="xs">
        <NavLink label="Home" active />
      </AppShell.Navbar>
      <AppShell.Main>
        <HomePage />
      </AppShell.Main>
    </AppShell>
  );
}
