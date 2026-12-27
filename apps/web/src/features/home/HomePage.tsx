import { Stack, Text, Title } from '@mantine/core';

export function HomePage() {
  return (
    <Stack>
      <Title order={2}>Welcome</Title>
      <Text>A small full-stack scaffold. Sign in with GitHub to see your account.</Text>
    </Stack>
  );
}
