import { expect, test, type Page } from '@playwright/test';

async function submit(page: Page, button: string, email: string, password: string) {
  await page.getByLabel('Email').fill(email);
  await page.getByRole('textbox', { name: 'Password' }).fill(password);
  await page.getByRole('main').getByRole('button', { name: button }).click();
}

test('register, sign out and sign in again', async ({ page }) => {
  const email = `e2e-${crypto.randomUUID()}@example.com`;

  await page.goto('/account');
  await expect(page).toHaveURL('/login');
  await expect(page.getByText('API: connected')).toBeVisible();

  await page.getByRole('main').getByRole('link', { name: 'Register' }).click();
  await submit(page, 'Register', email, 'short');
  await expect(page.getByText(/at least 8 characters/)).toBeVisible();

  await submit(page, 'Register', email, 'password1');
  await expect(page.getByText(`Signed in as ${email}`)).toBeVisible();
  await expect(page).toHaveURL('/account');

  await page.getByRole('button', { name: 'Sign out' }).click();
  await expect(page).toHaveURL('/login');

  await submit(page, 'Sign in', email, 'wrong-password');
  await expect(page.getByRole('alert')).toHaveText('Wrong email or password.');

  await submit(page, 'Sign in', email, 'password1');
  await expect(page.getByText(`Signed in as ${email}`)).toBeVisible();
});
