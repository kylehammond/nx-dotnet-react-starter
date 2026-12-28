import { Alert, Button, Group, Stack, Text } from '@mantine/core';
import { PageTitle } from '../../shared/ui/PageTitle';

const problems = {
  cancelled: 'You cancelled signing in with GitHub.',
  failed: "Something went wrong and you weren't signed in. Try again.",
  'not-allowed': "Your GitHub account isn't on the list of people who can use this app.",
  busy: 'Too many tries. Wait a minute, then try again.',
};
export type LoginProblem = keyof typeof problems;

export const isLoginProblem = (value: unknown): value is LoginProblem =>
  typeof value === 'string' && Object.hasOwn(problems, value);

export function LoginPage({ problem, next }: { problem?: LoginProblem; next?: string }) {
  return (
    <Stack maw={400}>
      <PageTitle>Sign in</PageTitle>
      {problem && (
        <Alert color={problem === 'cancelled' ? 'gray' : 'red'} role="alert">
          {problems[problem]}
        </Alert>
      )}
      <Text>We only see your public GitHub profile.</Text>
      <Group>
        {/* A normal page visit, not an API call: the API redirects to GitHub and back. */}
        <Button component="a" href={`/api/auth/login${next ? `?next=${encodeURIComponent(next)}` : ''}`}>
          Sign in with GitHub
        </Button>
      </Group>
    </Stack>
  );
}
