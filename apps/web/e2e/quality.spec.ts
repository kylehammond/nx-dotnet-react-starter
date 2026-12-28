import AxeBuilder from '@axe-core/playwright';
import { expect, test, type Page } from '@playwright/test';

const expectAccessible = async (page: Page) => {
  // Colours are misread while something fades in.
  await page.evaluate(() => Promise.all(document.getAnimations().map((a) => a.finished.catch(() => {}))));
  const { violations } = await new AxeBuilder({ page }).withTags(['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa']).analyze();
  expect(violations.map((v) => `${v.id}: ${v.nodes.map((n) => n.html).join(' ')}`)).toEqual([]);
};

test('pages anyone can open are accessible', async ({ page }) => {
  for (const [path, heading] of [
    ['/', 'Welcome'],
    ['/login?problem=failed', 'Sign in'],
    ['/nope', 'Page not found'],
  ]) {
    await page.goto(path);
    await expect(page.getByRole('heading', { name: heading })).toBeVisible();
    await expect(page.getByText('API: connected')).toBeVisible();
    await expectAccessible(page);
  }
});

test('pages for signed-in people are accessible', async ({ page }) => {
  await page.goto('/weather');
  await page.getByRole('link', { name: 'Sign in with GitHub' }).click();
  await page.getByRole('link', { name: 'Authorize as monalisa' }).click();
  await page.getByLabel('Find a place').fill('oslo');
  await page.keyboard.press('Enter');
  await page.getByRole('button', { name: 'Save Oslo, Norway' }).click();
  await expect(page.getByRole('region', { name: 'Oslo, Norway' }).getByText('drizzle')).toBeVisible();
  await expectAccessible(page);

  await page.getByRole('link', { name: 'Shopping list', exact: true }).click();
  await page.getByLabel('Product name, SKU or link').fill('Cordless drill');
  await page.getByLabel('Target price (optional)').fill('99.95');
  await page.keyboard.press('Enter');
  await expect(page.getByRole('region', { name: 'Cordless drill' }).getByText('Target: $99.95')).toBeVisible();
  await expectAccessible(page);
  await page.getByRole('button', { name: 'Edit Cordless drill' }).click();
  await expect(page.getByRole('button', { name: 'Cancel' })).toBeVisible();
  await expectAccessible(page);

  await page.getByRole('link', { name: 'Account' }).click();
  await expect(page.getByRole('table', { name: 'Recent activity' })).toBeVisible();
  await expectAccessible(page);

  await page.getByRole('button', { name: 'Delete account' }).click();
  await expect(page.getByRole('button', { name: 'Keep it' })).toBeFocused();
  await expectAccessible(page);
  await page.getByRole('button', { name: 'Delete it' }).click();
  await expect(page).toHaveURL('/');
});

test('an error in the browser is reported to the API', async ({ page }) => {
  await page.goto('/');
  const reported = page.waitForResponse('**/api/browser-errors');
  await page.evaluate(() => void setTimeout(() => { throw new Error('from the browser tests'); }));
  expect((await reported).status()).toBe(204);
});

test('a page that cannot load says so and recovers', async ({ page }) => {
  await page.route('**/api/auth/me', (route) => route.fulfill({ status: 404, json: { traceId: 'abc123' } }));
  await page.goto('/account');
  await expect(page.getByRole('alert')).toContainText('Reference: abc123');
  await page.unroute('**/api/auth/me');
  await page.getByRole('button', { name: 'Try again' }).click();
  await expect(page.getByRole('heading', { name: 'Sign in' })).toBeVisible();
});
