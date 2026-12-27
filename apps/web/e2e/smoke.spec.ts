import { expect, test } from '@playwright/test';

test('app shell renders without breaking the security policy', async ({ page }) => {
  const violations: string[] = [];
  page.on('console', (message) => {
    if (message.text().includes('Content Security Policy')) violations.push(message.text());
  });

  await page.goto('/');
  await expect(page).toHaveTitle('Welcome · .NET + React Starter');
  await expect(page.getByRole('heading', { name: '.NET + React Starter' })).toBeVisible();
  await expect(page.getByRole('heading', { name: 'Welcome' })).toBeVisible();
  await expect(page.getByText('API: connected')).toBeVisible();
  expect(violations).toEqual([]);
});

test('the menu works on a phone, by keyboard too', async ({ page }) => {
  await page.setViewportSize({ width: 375, height: 667 });
  await page.goto('/');
  const signIn = page.getByRole('navigation').getByRole('link', { name: 'Sign in' });
  await expect(page.getByRole('heading', { name: 'Welcome' })).toBeInViewport();
  await expect(signIn).not.toBeInViewport();

  await page.getByRole('button', { name: 'Menu' }).press('Enter');
  await expect(signIn).toBeInViewport();
  await signIn.press('Enter');

  await expect(page).toHaveURL('/login');
  await expect(signIn).not.toBeInViewport();
});

test('an unknown address offers a way back', async ({ page }) => {
  await page.goto('/nope');
  await page.getByRole('link', { name: 'Go to the home page' }).click();
  await expect(page.getByRole('heading', { name: 'Welcome' })).toBeVisible();
});
