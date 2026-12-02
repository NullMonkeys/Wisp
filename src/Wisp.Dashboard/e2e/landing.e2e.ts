import { expect, test } from './fake-api.ts';

test('logged out, it offers a login and shows the footer', async ({ page }) => {
	await page.goto('/');

	await expect(page.getByRole('heading', { level: 1 })).toHaveText(
		'A small, self-hosted Discord bot'
	);
	await expect(page.getByRole('main').getByRole('link', { name: 'Login' })).toHaveAttribute(
		'href',
		'/api/v1/auth/login'
	);
	await expect(page.getByRole('contentinfo')).toBeVisible();
});

test('logged in, it links to the dashboard instead', async ({ page, api }) => {
	api.logIn();
	await page.goto('/');

	await page.getByRole('main').getByRole('link', { name: 'Dashboard' }).click();

	await expect(page).toHaveURL('/guilds');
});

test('the header login comes back to the current page', async ({ page }) => {
	await page.goto('/?from=test');

	await expect(page.getByRole('banner').getByRole('link', { name: 'Login' })).toHaveAttribute(
		'href',
		'/api/v1/auth/login?returnUrl=%2F%3Ffrom%3Dtest'
	);
});

test('with reduced motion, the demos hold still on a finished step', async ({ page }) => {
	await page.emulateMedia({ reducedMotion: 'reduce' });
	await page.goto('/');

	const voice = page.getByRole('img', { name: /Discord channel list/ });
	await expect(voice).toContainText("Alex's channel");
	await expect(voice).toContainText('Sam');

	const commands = page.getByRole('img', { name: /join-roles/ });
	await expect(commands).toContainText('Status: enabled');
});
