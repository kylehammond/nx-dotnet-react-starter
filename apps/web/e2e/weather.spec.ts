import { expect, test } from '@playwright/test';

test('opening the weather leads through sign-in, then a place can be saved by keyboard', async ({ page }) => {
  await page.goto('/weather');
  await page.getByRole('link', { name: 'Sign in with GitHub' }).click();
  await page.getByRole('link', { name: 'Authorize as hubot' }).click();
  await expect(page).toHaveURL('/weather');

  const place = page.getByRole('region', { name: 'Oslo, Norway' });
  const remove = page.getByRole('button', { name: 'Remove Oslo, Norway' });
  await expect(remove.or(page.getByText("haven't saved any places"))).toBeVisible();
  if (await remove.isVisible()) await remove.click(); // left by an earlier run that failed

  await page.getByLabel('Find a place').fill('oslo');
  await page.keyboard.press('Enter');
  await page.getByRole('button', { name: 'Save Oslo, Norway' }).press('Enter');
  await expect(place.getByText('drizzle')).toBeVisible();

  await page.reload();
  await expect(place.getByText('drizzle')).toBeVisible();
  await remove.press('Enter');
  await expect(place).toHaveCount(0);
});
