import { Loader, Stack, Text } from '@mantine/core';
import { useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { $api } from '../../shared/api/client';
import { ErrorAlert } from '../../shared/ui/ErrorAlert';
import { PageTitle } from '../../shared/ui/PageTitle';
import { ItemCard } from './ItemCard';
import { ItemForm } from './ItemForm';
import { itemsKey } from './queries';

export function ItemsPage() {
  const queryClient = useQueryClient();
  const items = $api.useQuery('get', '/items');
  // A new key gives an empty form, ready for the next item.
  const [added, setAdded] = useState(0);
  const add = $api.useMutation('post', '/items', {
    onSuccess: () => {
      setAdded((n) => n + 1);
      return queryClient.invalidateQueries({ queryKey: itemsKey });
    },
  });

  return (
    <Stack maw={640}>
      <PageTitle>Shopping list</PageTitle>
      <ItemForm
        key={added}
        submitLabel="Add"
        saving={add.isPending}
        error={add.error}
        autoFocus={added > 0}
        onSubmit={(body) => add.mutate({ body })}
      />
      {items.isPending && <Loader aria-label="Loading your items" />}
      {items.isError && <ErrorAlert error={items.error} />}
      {items.data?.length === 0 && <Text>Nothing here yet. Add something to look for it in the shops.</Text>}
      {items.data?.map((item) => <ItemCard key={item.id} item={item} />)}
      {items.data && items.data.length > 0 && <Text size="sm">Shop links open in a new tab. Prices are in US dollars.</Text>}
    </Stack>
  );
}
