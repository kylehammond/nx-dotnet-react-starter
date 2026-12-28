import { expect, test } from '@playwright/test';

test('sign in with GitHub, stay signed in after a refresh, and sign out', async ({ page }) => {
  await page.goto('/account');
  await expect(page).toHaveURL('/login?next=%2Faccount');
  await expect(page.getByText('API: connected')).toBeVisible();

  await page.getByRole('link', { name: 'Sign in with GitHub' }).click();
  await page.getByRole('link', { name: 'Authorize', exact: true }).click();
  await expect(page).toHaveURL('/account');
  await expect(page.getByText('Signed in as octocat')).toBeVisible();

  await page.reload();
  await expect(page.getByText('Signed in as octocat')).toBeVisible();

  await page.getByRole('button', { name: 'Sign out', exact: true }).click();
  await expect(page).toHaveURL('/');
  await page.goto('/account');
  await expect(page).toHaveURL('/login?next=%2Faccount');
});

test('cancelling on GitHub explains what happened', async ({ page }) => {
  await page.goto('/login');
  await page.getByRole('link', { name: 'Sign in with GitHub' }).click();
  await page.getByRole('link', { name: 'Cancel' }).click();
  await expect(page.getByRole('alert')).toContainText('You cancelled');
});

test('signing out everywhere ends the session in other browsers too', async ({ browser }) => {
  const signIn = async () => {
    const page = await (await browser.newContext()).newPage();
    await page.goto('/login');
    await page.getByRole('link', { name: 'Sign in with GitHub' }).click();
    await page.getByRole('link', { name: 'Authorize', exact: true }).click();
    await expect(page).toHaveURL('/weather');
    await page.getByRole('link', { name: 'Account' }).click();
    await expect(page.getByText('Signed in as')).toBeVisible();
    return page;
  };
  const [here, elsewhere] = [await signIn(), await signIn()];

  await here.getByRole('button', { name: 'Sign out everywhere' }).click();
  await expect(here).toHaveURL('/');

  await elsewhere.reload();
  await expect(elsewhere).toHaveURL(/\/login/);
});

test('deleting an account signs out and starts over', async ({ page }) => {
  const signIn = async () => {
    await page.goto('/account');
    await page.getByRole('link', { name: 'Sign in with GitHub' }).click();
    await page.getByRole('link', { name: 'Authorize as mona', exact: true }).click();
    await expect(page.getByText('Signed in as mona')).toBeVisible();
  };
  await signIn();
  await page.getByRole('button', { name: 'Delete account' }).press('Enter');
  await page.getByRole('button', { name: 'Delete it' }).press('Enter');
  await expect(page).toHaveURL('/');

  await signIn();
  await expect(page.getByRole('table', { name: 'Recent activity' }).getByRole('row')).toHaveCount(3);
});
