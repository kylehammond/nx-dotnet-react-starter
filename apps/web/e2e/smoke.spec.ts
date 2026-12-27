import { expect, test } from '@playwright/test';

test('app shell renders without breaking the security policy', async ({ page }) => {
  const violations: string[] = [];
  page.on('console', (message) => {
    if (message.text().includes('Content Security Policy')) violations.push(message.text());
  });

  await page.goto('/');
  await expect(page).toHaveTitle('.NET + React Starter');
  await expect(page.getByRole('heading', { name: '.NET + React Starter' })).toBeVisible();
  await expect(page.getByRole('heading', { name: 'Welcome' })).toBeVisible();
  await expect(page.getByText('API: connected')).toBeVisible();
  expect(violations).toEqual([]);
});
