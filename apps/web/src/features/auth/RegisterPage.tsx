import { Text } from '@mantine/core';
import { $api } from '../../shared/api/client';
import { setToken } from '../../shared/api/session';
import { AnchorLink } from '../../shared/ui/links';
import { CredentialsForm } from './CredentialsForm';

export function RegisterPage() {
  const register = $api.useMutation('post', '/auth/register');
  const login = $api.useMutation('post', '/auth/login');

  return (
    <CredentialsForm
      title="Create an account"
      submitLabel="Register"
      passwordAutoComplete="new-password"
      onSubmit={async (body) => {
        await register.mutateAsync({ body });
        setToken((await login.mutateAsync({ body })).token);
      }}
      footer={
        <Text size="sm">
          Already registered? <AnchorLink to="/login">Sign in</AnchorLink>
        </Text>
      }
    />
  );
}
