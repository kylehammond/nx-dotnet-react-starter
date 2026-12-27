import { Stack, Text } from '@mantine/core';
import { AnchorLink } from '../shared/ui/links';
import { PageTitle } from '../shared/ui/PageTitle';

export function NotFoundPage() {
  return (
    <Stack>
      <PageTitle>Page not found</PageTitle>
      <Text>
        There's nothing at this address. <AnchorLink to="/">Go to the home page</AnchorLink>
      </Text>
    </Stack>
  );
}
