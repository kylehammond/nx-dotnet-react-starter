import { Button, Group, Stack, Text, Title } from '@mantine/core';
import { useQueryClient } from '@tanstack/react-query';
import { useNavigate } from '@tanstack/react-router';
import { $api } from '../../shared/api/client';
import { sessionQuery, useSession } from '../../shared/api/session';
import { ErrorAlert } from '../../shared/ui/ErrorAlert';
import { PageTitle } from '../../shared/ui/PageTitle';
import { Activity } from './Activity';
import { DeleteAccount } from './DeleteAccount';

export function AccountPage() {
  const queryClient = useQueryClient();
  const navigate = useNavigate();
  const session = useSession();

  // Leave first: this page would send someone without a session to sign in again.
  const onSuccess = async () => {
    await navigate({ to: '/' });
    // A check that's still on its way could bring the old session back.
    await queryClient.cancelQueries(sessionQuery);
    queryClient.setQueryData(sessionQuery.queryKey, null);
  };
  const logout = $api.useMutation('post', '/auth/logout', { onSuccess });
  const logoutEverywhere = $api.useMutation('post', '/auth/logout-everywhere', { onSuccess });
  const error = logout.error ?? logoutEverywhere.error;

  return (
    <Stack maw={640}>
      <PageTitle>Account</PageTitle>
      <Text>Signed in as {session?.login}</Text>
      {error && <ErrorAlert error={error} />}
      <Group>
        <Button variant="default" loading={logout.isPending} onClick={() => logout.mutate({})}>
          Sign out
        </Button>
        <Button variant="subtle" loading={logoutEverywhere.isPending} onClick={() => logoutEverywhere.mutate({})}>
          Sign out everywhere
        </Button>
      </Group>
      <Title order={3} size="h4" mt="md">
        Recent activity
      </Title>
      <Activity />
      <Title order={3} size="h4" mt="md">
        Delete account
      </Title>
      <DeleteAccount onDeleted={onSuccess} />
    </Stack>
  );
}
