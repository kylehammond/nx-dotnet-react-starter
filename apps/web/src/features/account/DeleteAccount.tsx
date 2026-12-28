import { Button, Group, Modal, Stack, Text } from '@mantine/core';
import { useDisclosure } from '@mantine/hooks';
import { $api } from '../../shared/api/client';
import { ErrorAlert } from '../../shared/ui/ErrorAlert';

export function DeleteAccount({ onDeleted }: { onDeleted: () => Promise<void> }) {
  const [asking, ask] = useDisclosure();
  const remove = $api.useMutation('delete', '/account', { onSuccess: onDeleted });

  return (
    <>
      <Text size="sm">
        This removes your account, your saved places and every session. We keep an anonymous record that an account was
        deleted.
      </Text>
      <Group>
        <Button color="red" variant="outline" onClick={ask.open}>
          Delete account
        </Button>
      </Group>
      <Modal opened={asking} onClose={ask.close} title="Delete your account?" closeButtonProps={{ 'aria-label': 'Close' }}>
        <Stack>
          <Text>This can't be undone.</Text>
          {remove.isError && <ErrorAlert error={remove.error} />}
          <Group>
            {/* The safe choice comes first, so it's the one that has focus. */}
            <Button variant="default" onClick={ask.close} data-autofocus>
              Keep it
            </Button>
            <Button color="red" loading={remove.isPending} onClick={() => remove.mutate({})}>
              Delete it
            </Button>
          </Group>
        </Stack>
      </Modal>
    </>
  );
}
