import { Anchor, Loader, Stack, Text } from '@mantine/core';
import { $api } from '../../shared/api/client';
import { ErrorAlert } from '../../shared/ui/ErrorAlert';
import { PageTitle } from '../../shared/ui/PageTitle';
import { PlaceCard } from './PlaceCard';
import { PlaceSearch } from './PlaceSearch';

export function WeatherPage() {
  const places = $api.useQuery('get', '/weather/places');

  return (
    <Stack maw={640}>
      <PageTitle>Weather</PageTitle>
      <PlaceSearch />
      {places.isPending && <Loader aria-label="Loading your places" />}
      {places.isError && <ErrorAlert error={places.error} />}
      {places.data?.length === 0 && <Text>You haven't saved any places yet. Search for one to see its forecast.</Text>}
      {places.data?.map((place) => <PlaceCard key={place.id} place={place} />)}
      <Text size="sm">
        Weather data by <Anchor href="https://open-meteo.com/" underline="always" inherit>Open-Meteo.com</Anchor>
      </Text>
    </Stack>
  );
}
