import { $api } from '../../shared/api/client';

export const itemsKey = $api.queryOptions('get', '/items').queryKey;
