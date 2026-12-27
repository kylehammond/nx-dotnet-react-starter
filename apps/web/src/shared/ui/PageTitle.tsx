import { Title } from '@mantine/core';
import { useDocumentTitle } from '@mantine/hooks';

/** The page's heading, also shown in the browser tab. */
export function PageTitle({ children }: { children: string }) {
  useDocumentTitle(`${children} · .NET + React Starter`);
  return <Title order={2}>{children}</Title>;
}
