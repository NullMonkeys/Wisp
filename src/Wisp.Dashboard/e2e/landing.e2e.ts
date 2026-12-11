import { version } from './support/data';
import { expect, test } from './support/fixtures';
import { problem } from './support/mock-api';

test.describe('landing page', () => {
	test('introduces Wisp to a logged-out visitor', async ({ page, api }) => {
		api.user = null;
		await page.goto('/');

		await expect(page).toHaveTitle('Wisp');
		await expect(
			page.getByRole('heading', { level: 1, name: 'A small, self-hosted Discord bot' })
		).toBeVisible();

		const main = page.getByRole('main');
		await expect(main.getByRole('link', { name: 'Login' })).toHaveAttribute(
			'href',
			'/api/v1/auth/login'
		);
		await expect(main.getByRole('link', { name: 'GitHub' })).toHaveAttribute(
			'href',
			'https://github.com/NullMonkeys/Wisp'
		);
		await expect(main.getByRole('link', { name: 'Dashboard' })).toHaveCount(0);

		const footer = page.getByRole('contentinfo');
		await expect(footer.getByText('MIT License')).toBeVisible();
		await expect(footer.getByRole('link', { name: 'Releases' })).toHaveAttribute(
			'href',
			'https://github.com/NullMonkeys/Wisp/releases'
		);
	});

	test('logs in with Discord from the header', async ({ page, api }) => {
		api.user = null;
		await page.goto('/');

		await page.getByRole('banner').getByRole('link', { name: 'Login' }).click();

		await expect(page).toHaveURL('/api/v1/auth/login');
		await expect(page.getByRole('heading', { name: 'Log in with Discord (mock)' })).toBeVisible();
	});

	test('shows a logged-in user their name and a way to the dashboard', async ({ page }) => {
		await page.goto('/');

		const header = page.getByRole('banner');
		await expect(header.getByRole('button', { name: 'Alex' })).toBeVisible();
		await expect(header.getByRole('link', { name: 'Login' })).toHaveCount(0);

		await page.getByRole('main').getByRole('link', { name: 'Dashboard' }).click();

		await expect(page).toHaveURL('/guilds');
		await expect(page.getByRole('heading', { level: 1, name: 'Servers' })).toBeVisible();
	});

	test('falls back to the username when the user has no display name', async ({ page, api }) => {
		api.user = { ...api.user!, globalName: null };
		await page.goto('/');

		await expect(page.getByRole('banner').getByRole('button', { name: 'alex' })).toBeVisible();
	});

	test('opens the dashboard from the user menu', async ({ page }) => {
		await page.goto('/');

		await page.getByRole('banner').getByRole('button', { name: 'Alex' }).click();
		await page.getByRole('menuitem', { name: 'Dashboard' }).click();

		await expect(page).toHaveURL('/guilds');
	});

	test('logs out from the user menu', async ({ page, api }) => {
		await page.goto('/');

		await page.getByRole('banner').getByRole('button', { name: 'Alex' }).click();
		await page.getByRole('menuitem', { name: 'Log Out' }).click();

		await expect(page.getByRole('banner').getByRole('link', { name: 'Login' })).toBeVisible();
		expect(api.count('POST', '/api/v1/auth/logout')).toBe(1);
		await expect(page).toHaveURL('/');
	});

	test('switches the theme from the user menu', async ({ page }) => {
		await page.goto('/');

		await page.getByRole('banner').getByRole('button', { name: 'Alex' }).click();
		await page.getByRole('menuitem', { name: /theme/i }).hover();
		await page.getByRole('menuitemradio', { name: 'Dark' }).click();

		await expect(page.locator('html')).toHaveClass(/\bdark\b/);

		await page.reload();
		await expect(page.locator('html')).toHaveClass(/\bdark\b/);
	});
});

test.describe('footer version', () => {
	test('shows the running version', async ({ page, api }) => {
		api.user = null;
		await page.goto('/');

		const footer = page.getByRole('contentinfo');
		await expect(footer.getByText('v1.4.2', { exact: true })).toBeVisible();
		await expect(footer.getByRole('link', { name: /available/ })).toHaveCount(0);
	});

	test('links to a newer release to anyone', async ({ page, api }) => {
		api.user = null;
		api.version = version({
			latest: '1.5.0',
			updateAvailable: true,
			releaseUrl: 'https://github.com/NullMonkeys/Wisp/releases/tag/v1.5.0'
		});
		await page.goto('/');

		const footer = page.getByRole('contentinfo');
		await expect(footer.getByText('v1.4.2', { exact: true })).toBeVisible();
		await expect(footer.getByRole('link', { name: 'v1.5.0 available' })).toHaveAttribute(
			'href',
			'https://github.com/NullMonkeys/Wisp/releases/tag/v1.5.0'
		);
	});

	test('leaves the version out when it cannot be loaded', async ({ page, api }) => {
		api.override('GET', '/api/v1/version', { status: 500, body: problem(500) });
		await page.goto('/');

		await expect.poll(() => api.count('GET', '/api/v1/version')).toBe(1);
		const footer = page.getByRole('contentinfo');
		await expect(footer.getByText('MIT License')).toBeVisible();
		await expect(footer.getByText(/^v\d/)).toHaveCount(0);
	});
});

test.describe('login errors', () => {
	test('says the login was cancelled and cleans up the address', async ({ page, api }) => {
		api.user = null;
		await page.goto('/?auth_error=access_denied');

		await expect(page.getByText('Login cancelled')).toBeVisible();
		await expect(page).toHaveURL('/');
	});

	test('says the login failed', async ({ page, api }) => {
		api.user = null;
		await page.goto('/?auth_error=server_error&keep=1');

		await expect(page.getByText("Couldn't log in")).toBeVisible();
		await expect(
			page.getByText("The login with Discord didn't go through. Try again.")
		).toBeVisible();
		await expect(page).toHaveURL('/?keep=1');
	});
});

test.describe('error page', () => {
	test('says when a page does not exist', async ({ page }) => {
		await page.goto('/no/such/page');

		await expect(page).toHaveTitle('Page not found | Wisp');
		await expect(page.getByRole('img', { name: 'Error 404' })).toBeVisible();
		await expect(page.getByRole('button', { name: 'Try again' })).toHaveCount(0);

		await page.getByRole('link', { name: 'Back to home' }).click();
		await expect(page).toHaveURL('/');
	});
});
