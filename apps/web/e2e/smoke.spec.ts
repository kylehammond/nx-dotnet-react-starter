import { expect, test } from '@playwright/test';

test('app shell renders', async ({ page }) => {
  await page.goto('/');
  await expect(page).toHaveTitle('Claude Code Test');
  await expect(page.getByRole('heading', { name: 'Claude Code Test' })).toBeVisible();
  await expect(page.getByRole('heading', { name: 'Welcome' })).toBeVisible();
});
