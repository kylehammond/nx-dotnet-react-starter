import { Stack, Text, Title } from '@mantine/core';

export function HomePage() {
  return (
    <Stack>
      <Title order={2}>Welcome</Title>
      <Text>This is the web shell. Features will be added as slices under src/features.</Text>
    </Stack>
  );
}
