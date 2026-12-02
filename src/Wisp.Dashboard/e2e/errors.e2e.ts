import { expect, test } from './fake-api.ts';

test('a cancelled login shows a toast and cleans up the address', async ({ page }) => {
	await page.goto('/?auth_error=access_denied');

	await expect(page.getByText('Login cancelled')).toBeVisible();
	await expect(page).toHaveURL('/');
});

test('a failed login shows an error toast', async ({ page }) => {
	await page.goto('/?auth_error=login_failed');

	await expect(page.getByText("Couldn't log in")).toBeVisible();
	await expect(
		page.getByText("The login with Discord didn't go through. Try again.")
	).toBeVisible();
	await expect(page).toHaveURL('/');
});

test('cancelling a login from /guilds goes home instead of back to Discord', async ({
	page,
	api
}) => {
	await page.goto('/guilds?auth_error=access_denied');

	await expect(page).toHaveURL('/');
	await expect(page.getByText('Login cancelled')).toBeVisible();
	expect(api.visitsTo('/api/v1/auth/login')).toHaveLength(0);
});

test('an unknown page shows the 404 page', async ({ page }) => {
	await page.goto('/no-such-page');

	await expect(page.getByRole('heading', { name: 'Page not found' })).toBeVisible();
	await expect(page.getByRole('button', { name: 'Try again' })).toHaveCount(0);

	await page.getByRole('link', { name: 'Back to home' }).click();
	await expect(page).toHaveURL('/');
});
