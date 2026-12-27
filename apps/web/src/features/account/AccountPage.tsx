import { Alert, Button, Group, Loader, Stack, Text, Title } from '@mantine/core';
import { $api } from '../../shared/api/client';
import { toErrorResponse } from '../../shared/api/errors';
import { setToken } from '../../shared/api/session';

export function AccountPage() {
  const me = $api.useQuery('get', '/auth/me');

  return (
    <Stack>
      <Title order={2}>Account</Title>
      {me.isPending && <Loader aria-label="Loading account" />}
      {me.isError && <Alert color="red">{toErrorResponse(me.error).message}</Alert>}
      {me.isSuccess && <Text>Signed in as {me.data.email}</Text>}
      <Group>
        <Button variant="default" onClick={() => setToken(null)}>
          Sign out
        </Button>
      </Group>
    </Stack>
  );
}
