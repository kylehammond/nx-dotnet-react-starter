import { Loader, Table, Text } from '@mantine/core';
import type { Schemas } from '@starter/api-client';
import { $api } from '../../shared/api/client';
import { ErrorAlert } from '../../shared/ui/ErrorAlert';

const descriptions: Record<Schemas['AuditAction'], string> = {
  AccountCreated: 'Account created',
  SignedIn: 'Signed in',
  SignedOut: 'Signed out',
  SignedOutEverywhere: 'Signed out everywhere',
  AccountDeleted: 'Account deleted',
};

export function Activity() {
  const activity = $api.useQuery('get', '/account/activity');
  if (activity.isPending) return <Loader size="sm" aria-label="Loading your activity" />;
  if (activity.isError) return <ErrorAlert error={activity.error} />;

  return (
    <>
      <Text size="sm">See a sign-in that wasn't you? Use "Sign out everywhere", then check your GitHub account.</Text>
      <Table aria-label="Recent activity">
        <Table.Thead>
          <Table.Tr>
            <Table.Th>What</Table.Th>
            <Table.Th>When</Table.Th>
          </Table.Tr>
        </Table.Thead>
        <Table.Tbody>
          {activity.data.map(({ at, action }) => (
            <Table.Tr key={at + action}>
              <Table.Td>{descriptions[action]}</Table.Td>
              <Table.Td>{new Date(at).toLocaleString()}</Table.Td>
            </Table.Tr>
          ))}
        </Table.Tbody>
      </Table>
    </>
  );
}
