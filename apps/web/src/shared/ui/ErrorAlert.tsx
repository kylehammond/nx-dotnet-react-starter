import { Alert, Text } from '@mantine/core';
import type { ReactNode } from 'react';
import { toApiError } from '../api/errors';

export function ErrorAlert({ error, children }: { error: unknown; children?: ReactNode }) {
  const { message, reference } = toApiError(error);
  return (
    <Alert color="red" role="alert">
      <Text size="sm">{message}</Text>
      {reference && (
        <Text size="xs" c="dimmed">
          Reference: {reference}
        </Text>
      )}
      {children}
    </Alert>
  );
}
