import { Badge } from '@mantine/core';
import { $api } from '../../shared/api/client';

export function HealthStatus() {
  const health = $api.useQuery('get', '/health', {}, { refetchInterval: 30_000, retry: false });

  if (health.isPending) return <Badge variant="dot" color="gray">API: checking</Badge>;
  if (health.isError) return <Badge variant="dot" color="red">API: not connected</Badge>;
  return <Badge variant="dot" color="green">API: connected</Badge>;
}
