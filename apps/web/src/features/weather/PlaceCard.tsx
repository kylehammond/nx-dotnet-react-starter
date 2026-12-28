import { Button, Card, Group, Loader, Stack, Text, Title } from '@mantine/core';
import { useQueryClient } from '@tanstack/react-query';
import type { Schemas } from '@starter/api-client';
import { $api } from '../../shared/api/client';
import { ErrorAlert } from '../../shared/ui/ErrorAlert';
import { formatDay, formatTemperature, placeName } from './format';
import { placesKey } from './queries';

export function PlaceCard({ place }: { place: Schemas['SavedPlaceResponse'] }) {
  const queryClient = useQueryClient();
  const params = { path: { id: place.id } };
  const forecast = $api.useQuery(
    'get',
    '/weather/places/{id}/forecast',
    { params },
    // The service updates every 15 minutes.
    { staleTime: 15 * 60_000 },
  );
  const remove = $api.useMutation('delete', '/weather/places/{id}', {
    onSuccess: () => queryClient.invalidateQueries({ queryKey: placesKey }),
  });

  return (
    <Card withBorder component="section" aria-label={placeName(place)}>
      <Group justify="space-between" wrap="nowrap" mb="xs">
        <Title order={3} size="h4">
          {placeName(place)}
        </Title>
        <Button
          size="xs"
          variant="default"
          aria-label={`Remove ${placeName(place)}`}
          loading={remove.isPending}
          onClick={() => remove.mutate({ params })}
        >
          Remove
        </Button>
      </Group>
      {remove.isError && <ErrorAlert error={remove.error} />}
      {forecast.isPending && <Loader size="sm" aria-label="Loading the forecast" />}
      {forecast.isError && <ErrorAlert error={forecast.error} />}
      {forecast.data && (
        <Stack gap="xs">
          <Text>
            Now {formatTemperature(forecast.data.temperature)}, {forecast.data.conditions.toLowerCase()}
          </Text>
          <Group component="ul" p={0} m={0} gap="lg" style={{ listStyle: 'none' }}>
            {forecast.data.days.map((day) => (
              <li key={day.date}>
                <Text size="sm" fw={600}>
                  {formatDay(day.date)}
                </Text>
                <Text size="sm">{day.conditions}</Text>
                <Text size="sm">
                  {formatTemperature(day.low)} to {formatTemperature(day.high)}
                </Text>
              </li>
            ))}
          </Group>
        </Stack>
      )}
    </Card>
  );
}
