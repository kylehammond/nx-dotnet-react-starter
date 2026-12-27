import { Stack, Text, Title } from '@mantine/core';

export function HomePage() {
  return (
    <Stack>
      <Title order={2}>Welcome</Title>
      <Text>A small full-stack scaffold. Register or sign in to see your account.</Text>
    </Stack>
  );
}
