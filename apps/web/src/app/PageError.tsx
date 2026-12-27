import { Button, Group } from '@mantine/core';
import { useRouter } from '@tanstack/react-router';
import { ErrorAlert } from '../shared/ui/ErrorAlert';

/** Shown in place of a page that failed. The menu around it keeps working. */
export function PageError({ error }: { error: unknown }) {
  const router = useRouter();
  return (
    <ErrorAlert error={error}>
      <Group mt="sm">
        <Button variant="default" size="xs" onClick={() => void router.invalidate()}>
          Try again
        </Button>
      </Group>
    </ErrorAlert>
  );
}
