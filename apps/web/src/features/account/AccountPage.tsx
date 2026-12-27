import { Alert, Button, Group, Stack, Text } from '@mantine/core';
import { useQueryClient } from '@tanstack/react-query';
import { Navigate } from '@tanstack/react-router';
import { $api } from '../../shared/api/client';
import { toApiError } from '../../shared/api/errors';
import { sessionQuery, useSession } from '../../shared/api/session';
import { PageTitle } from '../../shared/ui/PageTitle';

export function AccountPage() {
  const queryClient = useQueryClient();
  const session = useSession();
  const logout = $api.useMutation('post', '/auth/logout', {
    onSuccess: () => queryClient.setQueryData(sessionQuery.queryKey, null),
  });

  // Signed out here, or the session expired.
  if (!session) return <Navigate to="/login" />;

  return (
    <Stack>
      <PageTitle>Account</PageTitle>
      <Text>Signed in as {session.login}</Text>
      {logout.isError && <Alert color="red">{toApiError(logout.error).message}</Alert>}
      <Group>
        <Button variant="default" loading={logout.isPending} onClick={() => logout.mutate({})}>
          Sign out
        </Button>
      </Group>
    </Stack>
  );
}
