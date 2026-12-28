import { expect, test } from '@playwright/test';

test('an item can be added, changed and removed by keyboard, and is still there after a reload', async ({ page }) => {
  await page.goto('/shopping-list');
  await page.getByRole('link', { name: 'Sign in with GitHub' }).click();
  await page.getByRole('link', { name: 'Authorize as hubot' }).click();
  await expect(page).toHaveURL('/shopping-list');

  const name = `Drill ${Date.now()}`; // never the same as one left by an earlier run
  await page.getByLabel('Product name, SKU or link').fill(name);
  await page.keyboard.press('Enter');
  const item = page.getByRole('region', { name, exact: true });
  await expect(item.getByRole('link', { name: 'eBay' })).toHaveAttribute('href', /ebay\.com.*Drill%20\d+/);

  await page.getByRole('button', { name: `Edit ${name}` }).press('Enter');
  await page.getByRole('region', { name: `Edit ${name}` }).getByLabel('Target price (optional)').fill('80');
  await page.keyboard.press('Enter');
  await expect(item.getByText('Target: $80.00')).toBeVisible();

  await page.reload();
  await expect(item.getByText('Target: $80.00')).toBeVisible();
  await page.getByRole('button', { name: `Remove ${name}` }).press('Enter');
  await expect(item).toHaveCount(0);
});
