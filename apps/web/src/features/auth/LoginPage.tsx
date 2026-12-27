import { Text } from '@mantine/core';
import { $api } from '../../shared/api/client';
import { setToken } from '../../shared/api/session';
import { AnchorLink } from '../../shared/ui/links';
import { CredentialsForm } from './CredentialsForm';

export function LoginPage() {
  const login = $api.useMutation('post', '/auth/login');

  return (
    <CredentialsForm
      title="Sign in"
      submitLabel="Sign in"
      passwordAutoComplete="current-password"
      unauthorizedMessage="Wrong email or password."
      onSubmit={async (body) => setToken((await login.mutateAsync({ body })).token)}
      footer={
        <Text size="sm">
          No account yet? <AnchorLink to="/register">Register</AnchorLink>
        </Text>
      }
    />
  );
}
