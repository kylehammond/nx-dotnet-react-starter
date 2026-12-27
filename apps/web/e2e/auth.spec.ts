import { expect, test } from '@playwright/test';

test('sign in with GitHub, stay signed in after a refresh, and sign out', async ({ page }) => {
  await page.goto('/account');
  await expect(page).toHaveURL('/login');
  await expect(page.getByText('API: connected')).toBeVisible();

  await page.getByRole('link', { name: 'Sign in with GitHub' }).click();
  await page.getByRole('link', { name: 'Authorize' }).click();
  await expect(page).toHaveURL('/account');
  await expect(page.getByText('Signed in as octocat')).toBeVisible();

  await page.reload();
  await expect(page.getByText('Signed in as octocat')).toBeVisible();

  await page.getByRole('button', { name: 'Sign out' }).click();
  await expect(page).toHaveURL('/login');
  await page.goto('/account');
  await expect(page).toHaveURL('/login');
});

test('cancelling on GitHub explains what happened', async ({ page }) => {
  await page.goto('/login');
  await page.getByRole('link', { name: 'Sign in with GitHub' }).click();
  await page.getByRole('link', { name: 'Cancel' }).click();
  await expect(page.getByRole('alert')).toContainText("didn't finish");
});
