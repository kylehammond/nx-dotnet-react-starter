import { Badge } from '@mantine/core';
import { $api } from '../../shared/api/client';

export function HealthStatus() {
  const health = $api.useQuery('get', '/health', {}, { refetchInterval: 30_000, retry: false });

  if (health.isPending) return <Badge color="gray">API: checking</Badge>;
  if (health.isError) return <Badge color="red">API: not connected</Badge>;
  return <Badge color="green">API: connected</Badge>;
}
