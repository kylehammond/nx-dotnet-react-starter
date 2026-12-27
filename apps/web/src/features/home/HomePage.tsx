import { Stack, Text } from '@mantine/core';
import { PageTitle } from '../../shared/ui/PageTitle';

export function HomePage() {
  return (
    <Stack>
      <PageTitle>Welcome</PageTitle>
      <Text>A small full-stack scaffold. Sign in with GitHub to see your account.</Text>
    </Stack>
  );
}
