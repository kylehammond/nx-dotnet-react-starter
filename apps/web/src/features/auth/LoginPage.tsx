import { Alert, Button, Group, Stack, Text, Title } from '@mantine/core';

export function LoginPage({ failed }: { failed?: boolean }) {
  return (
    <Stack maw={400}>
      <Title order={2}>Sign in</Title>
      {failed && (
        <Alert color="red" role="alert">
          Signing in with GitHub didn't finish. Try again.
        </Alert>
      )}
      <Text>We only see your public GitHub profile.</Text>
      <Group>
        {/* A normal page visit, not an API call: the API redirects to GitHub and back. */}
        <Button component="a" href="/api/auth/login">
          Sign in with GitHub
        </Button>
      </Group>
    </Stack>
  );
}
