import { Button, Group, Stack, Text, TextInput } from '@mantine/core';
import { useQueryClient } from '@tanstack/react-query';
import { useState, type FormEvent } from 'react';
import { $api } from '../../shared/api/client';
import { ErrorAlert } from '../../shared/ui/ErrorAlert';
import { placeName } from './format';
import { placesKey } from './queries';

export function PlaceSearch() {
  const queryClient = useQueryClient();
  const [text, setText] = useState('');
  // What was last searched for. Empty hides the results.
  const [name, setName] = useState('');

  const search = $api.useQuery(
    'get',
    '/weather/search',
    { params: { query: { name } } },
    { enabled: name !== '', staleTime: Infinity },
  );
  const save = $api.useMutation('post', '/weather/places', {
    onSuccess: () => {
      setText('');
      setName('');
      return queryClient.invalidateQueries({ queryKey: placesKey });
    },
  });

  const submit = (event: FormEvent) => {
    event.preventDefault();
    save.reset();
    setName(text.trim());
  };

  return (
    <Stack gap="xs">
      <form onSubmit={submit} role="search">
        <Group align="end" gap="xs">
          <TextInput
            label="Find a place"
            value={text}
            onChange={(e) => setText(e.currentTarget.value)}
            minLength={2}
            maxLength={200}
            required
            withAsterisk={false}
            flex={1}
          />
          <Button type="submit" loading={search.isFetching}>
            Search
          </Button>
        </Group>
      </form>
      {name !== '' && (
        <>
          {search.isError && <ErrorAlert error={search.error} />}
          {save.isError && <ErrorAlert error={save.error} />}
          {search.data?.length === 0 && <Text role="status">No places match "{name}".</Text>}
          {search.data?.map((place) => (
            <Group key={`${place.latitude},${place.longitude}`} justify="space-between" wrap="nowrap">
              <Text>{placeName(place)}</Text>
              <Button
                size="xs"
                variant="default"
                aria-label={`Save ${placeName(place)}`}
                disabled={save.isPending}
                onClick={() => save.mutate({ body: place })}
              >
                Save
              </Button>
            </Group>
          ))}
        </>
      )}
    </Stack>
  );
}
