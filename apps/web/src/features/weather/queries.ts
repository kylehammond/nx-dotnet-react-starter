import { $api } from '../../shared/api/client';

export const placesKey = $api.queryOptions('get', '/weather/places').queryKey;
