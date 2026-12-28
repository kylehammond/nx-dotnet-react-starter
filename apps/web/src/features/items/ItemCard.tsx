import { Anchor, Button, Card, Group, Stack, Text, Title } from '@mantine/core';
import type { Schemas } from '@starter/api-client';
import { useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { $api } from '../../shared/api/client';
import { ErrorAlert } from '../../shared/ui/ErrorAlert';
import { formatPrice, itemName } from './format';
import { ItemForm } from './ItemForm';
import { itemsKey } from './queries';
import { shopSearches, webLink } from './shops';

export function ItemCard({ item }: { item: Schemas['ItemResponse'] }) {
  const queryClient = useQueryClient();
  const [mode, setMode] = useState<'new' | 'editing' | 'edited'>('new');
  const params = { path: { id: item.id } };
  const refresh = () => queryClient.invalidateQueries({ queryKey: itemsKey });
  const update = $api.useMutation('put', '/items/{id}', {
    onSuccess: async () => {
      await refresh();
      setMode('edited');
    },
  });
  const remove = $api.useMutation('delete', '/items/{id}', { onSuccess: refresh });

  const name = itemName(item.text);
  const link = webLink(item.text);
  const links = link ? [{ name: 'Open link', url: link.href }] : shopSearches(item.text);

  if (mode === 'editing')
    return (
      <Card withBorder component="section" aria-label={`Edit ${name}`}>
        <ItemForm
          item={item}
          submitLabel="Save"
          saving={update.isPending}
          error={update.error}
          autoFocus
          onSubmit={(body) => update.mutate({ params, body })}
          onCancel={() => {
            update.reset();
            setMode('edited');
          }}
        />
      </Card>
    );

  return (
    <Card withBorder component="section" aria-label={name}>
      <Group justify="space-between" align="start" wrap="nowrap" mb="xs">
        <Title order={3} size="h4" style={{ overflowWrap: 'anywhere' }}>
          {name}
        </Title>
        <Group gap="xs" wrap="nowrap">
          {/* Back from the form, keep the keyboard where it was. */}
          <Button
            size="xs"
            variant="default"
            aria-label={`Edit ${name}`}
            autoFocus={mode === 'edited'}
            onClick={() => setMode('editing')}
          >
            Edit
          </Button>
          <Button
            size="xs"
            variant="default"
            aria-label={`Remove ${name}`}
            loading={remove.isPending}
            onClick={() => remove.mutate({ params })}
          >
            Remove
          </Button>
        </Group>
      </Group>
      <Stack gap="xs">
        {remove.isError && <ErrorAlert error={remove.error} />}
        {item.note && <Text style={{ overflowWrap: 'anywhere' }}>{item.note}</Text>}
        {item.targetPrice != null && <Text>Target: {formatPrice(item.targetPrice)}</Text>}
        <Group component="ul" aria-label={`Shops for ${name}`} p={0} m={0} gap="md" style={{ listStyle: 'none' }}>
          {links.map(({ name: shop, url }) => (
            <li key={shop}>
              <Anchor href={url} target="_blank" rel="noopener noreferrer" underline="always">
                {shop}
              </Anchor>
            </li>
          ))}
        </Group>
      </Stack>
    </Card>
  );
}
