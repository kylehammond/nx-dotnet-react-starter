import { Alert, Button, PasswordInput, Stack, TextInput, Title } from '@mantine/core';
import { useForm } from '@mantine/form';
import { useState, type ReactNode } from 'react';
import { toErrorResponse } from '../../shared/api/errors';

export interface Credentials {
  email: string;
  password: string;
}

interface Props {
  title: string;
  submitLabel: string;
  passwordAutoComplete: 'current-password' | 'new-password';
  onSubmit: (credentials: Credentials) => Promise<void>;
  /** Message for a 401, which the API sends without any details. */
  unauthorizedMessage?: string;
  footer: ReactNode;
}

export function CredentialsForm(props: Props) {
  const form = useForm<Credentials>({ initialValues: { email: '', password: '' } });
  const [message, setMessage] = useState<string | null>(null);

  const handleSubmit = form.onSubmit(async (credentials) => {
    setMessage(null);
    try {
      await props.onSubmit(credentials);
    } catch (thrown) {
      const error = toErrorResponse(thrown);
      const { email, password } = error.errors;
      if (email || password) form.setErrors({ email: email?.[0], password: password?.[0] });
      else setMessage(error.statusCode === 401 ? (props.unauthorizedMessage ?? error.message) : error.message);
    }
  });

  return (
    <form onSubmit={handleSubmit}>
      <Stack maw={400}>
        <Title order={2}>{props.title}</Title>
        {message && (
          <Alert color="red" role="alert">
            {message}
          </Alert>
        )}
        <TextInput label="Email" type="email" autoComplete="email" required {...form.getInputProps('email')} />
        <PasswordInput
          label="Password"
          autoComplete={props.passwordAutoComplete}
          required
          {...form.getInputProps('password')}
        />
        <Button type="submit" loading={form.submitting}>
          {props.submitLabel}
        </Button>
        {props.footer}
      </Stack>
    </form>
  );
}
