import { expect, test } from './support/fixtures';

test.describe('settings page', () => {
	test('opens from the user menu', async ({ page }) => {
		await page.goto('/');

		await page.getByRole('banner').getByRole('button', { name: 'Alex' }).click();
		await page.getByRole('menuitem', { name: 'Settings' }).click();

		await expect(page).toHaveURL('/settings');
		await expect(page).toHaveTitle('Settings | Wisp');
		await expect(page.getByRole('heading', { level: 1, name: 'Settings' })).toBeVisible();
	});

	test('says API keys are coming soon', async ({ page }) => {
		await page.goto('/settings');

		const apiKeys = page.getByRole('region', { name: /API keys/ });
		await expect(apiKeys.getByText('Coming soon')).toBeVisible();
		await expect(apiKeys.getByText('API keys are on their way')).toBeVisible();
	});

	test('turns keyboard shortcuts off and remembers it', async ({ page }) => {
		await page.goto('/settings');

		const toggle = page.getByRole('switch', { name: 'Use keyboard shortcuts' });
		await expect(toggle).toBeChecked();
		await toggle.click();
		await expect(toggle).not.toBeChecked();

		await page.keyboard.press('g');
		await page.keyboard.press('h');
		await page.waitForTimeout(250);
		await expect(page).toHaveURL('/settings');

		await page.reload();
		await expect(page.getByRole('switch', { name: 'Use keyboard shortcuts' })).not.toBeChecked();

		await page.getByRole('banner').getByRole('button', { name: 'Alex' }).click();
		const logOut = page.getByRole('menuitem', { name: 'Log Out' });
		await expect(logOut).not.toHaveAttribute('aria-keyshortcuts');
		await expect(logOut).not.toContainText('Q');
	});

	test('keeps keyboard shortcuts on by default', async ({ page }) => {
		await page.goto('/settings');
		await expect(page.getByRole('heading', { level: 1, name: 'Settings' })).toBeVisible();

		await page.keyboard.press('g');
		await page.keyboard.press('h');

		await expect(page).toHaveURL('/');
	});

	test('sends a logged-out visitor to log in, coming back to settings', async ({ page, api }) => {
		api.user = null;
		await page.goto('/settings');

		await expect(page).toHaveURL('/api/v1/auth/login?returnUrl=%2Fsettings');
	});
});
