import { Stack, Text } from '@mantine/core';
import { useSession } from '../../shared/api/session';
import { AnchorLink } from '../../shared/ui/links';
import { PageTitle } from '../../shared/ui/PageTitle';

export function HomePage() {
  const session = useSession();
  return (
    <Stack>
      <PageTitle>Welcome</PageTitle>
      {session ? (
        <Text>
          Welcome back, {session.login}. <AnchorLink to="/weather">See your weather</AnchorLink> or{' '}
          <AnchorLink to="/shopping-list">your shopping list</AnchorLink>.
        </Text>
      ) : (
        <Text>
          Save places and see their forecast, and keep a list of things to buy. <AnchorLink to="/login">Sign in with GitHub</AnchorLink> to start.
        </Text>
      )}
    </Stack>
  );
}
