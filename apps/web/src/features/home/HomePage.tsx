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
          Welcome back, {session.login}. <AnchorLink to="/account">Go to your account</AnchorLink>
        </Text>
      ) : (
        <Text>
          A small full-stack scaffold. <AnchorLink to="/login">Sign in with GitHub</AnchorLink> to see your account.
        </Text>
      )}
    </Stack>
  );
}
