import { expect, test } from './support/fixtures';
import { apiKey } from './support/data';
import { problem } from './support/mock-api';

test.describe('settings page', () => {
	test('opens from the user menu', async ({ page }) => {
		await page.goto('/');

		await page.getByRole('banner').getByRole('button', { name: 'Alex' }).click();
		await page.getByRole('menuitem', { name: 'Settings' }).click();

		await expect(page).toHaveURL('/settings');
		await expect(page).toHaveTitle('Settings | Wisp');
		await expect(page.getByRole('heading', { level: 1, name: 'Settings' })).toBeVisible();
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

	test.describe('API keys', () => {
		test('starts empty and creates a key that is shown only once', async ({ page, api }) => {
			await page.context().grantPermissions(['clipboard-read', 'clipboard-write']);
			await page.goto('/settings');

			const apiKeys = page.getByRole('region', { name: 'API keys' });
			await expect(apiKeys.getByText('No API keys yet')).toBeVisible();
			await apiKeys.getByRole('button', { name: 'Create key' }).click();

			const dialog = page.getByRole('dialog', { name: 'Create API key' });
			await dialog.getByLabel('Name').fill('Home Assistant');
			await dialog.getByRole('button', { name: 'Create key' }).click();

			const created = page.getByRole('dialog', { name: 'Copy your new key' });
			await expect(created.getByRole('textbox', { name: 'API key' })).toHaveValue(api.nextApiKey);
			await created.getByRole('button', { name: 'Copy key' }).click();
			await expect(created.getByRole('button', { name: 'Copied' })).toBeVisible();
			expect(await page.evaluate(() => navigator.clipboard.readText())).toBe(api.nextApiKey);

			expect(api.requests('POST', '/api/v1/users/@me/api-keys')[0].body).toEqual({
				name: 'Home Assistant',
				expiresInDays: 90
			});

			await created.getByRole('button', { name: 'Done' }).click();
			await expect(created).toBeHidden();

			const row = apiKeys.getByRole('row', { name: /Home Assistant/ });
			await expect(row).toContainText('wisp_3f9a1c7e…');
			await expect(row).toContainText('Never');
			await expect(apiKeys).not.toContainText(api.nextApiKey);
		});

		test('can make a key that never expires', async ({ page, api }) => {
			await page.goto('/settings');

			await page.getByRole('button', { name: 'Create key' }).click();
			const dialog = page.getByRole('dialog', { name: 'Create API key' });
			await dialog.getByLabel('Name').fill('Forever');
			await dialog.getByRole('combobox', { name: 'Expires' }).click();
			await page.getByRole('option', { name: 'No expiration' }).click();
			await dialog.getByRole('button', { name: 'Create key' }).click();

			await expect(page.getByRole('dialog', { name: 'Copy your new key' })).toBeVisible();
			expect(api.requests('POST', '/api/v1/users/@me/api-keys')[0].body).toMatchObject({
				expiresInDays: null
			});
		});

		test('asks for a name', async ({ page, api }) => {
			await page.goto('/settings');

			await page.getByRole('button', { name: 'Create key' }).click();
			const dialog = page.getByRole('dialog', { name: 'Create API key' });
			await dialog.getByRole('button', { name: 'Create key' }).click();

			await expect(dialog.getByText('Give the key a name.')).toBeVisible();
			expect(api.count('POST', '/api/v1/users/@me/api-keys')).toBe(0);
		});

		test('shows why the API refused a key', async ({ page, api }) => {
			api.override('POST', '/api/v1/users/@me/api-keys', {
				status: 409,
				body: problem(409, 'You can have at most 10 API keys. Delete one to make room.')
			});
			await page.goto('/settings');

			await page.getByRole('button', { name: 'Create key' }).click();
			const dialog = page.getByRole('dialog', { name: 'Create API key' });
			await dialog.getByLabel('Name').fill('Eleventh');
			await dialog.getByRole('button', { name: 'Create key' }).click();

			await expect(page.getByText("Couldn't create the key")).toBeVisible();
			await expect(page.getByText('You can have at most 10 API keys.')).toBeVisible();
			await expect(dialog).toBeVisible();
		});

		test('lists keys newest first with when they were used and expire', async ({ page, api }) => {
			api.apiKeys = [
				apiKey('older', 'Old script', {
					createdAt: '2026-01-01T09:00:00Z',
					expiresAt: '2026-02-01T09:00:00Z'
				}),
				apiKey('newer', 'Grafana', {
					createdAt: '2026-03-01T09:00:00Z',
					lastUsedAt: new Date(Date.now() - 2 * 3_600_000).toISOString(),
					expiresAt: '2099-06-01T09:00:00Z'
				})
			];
			await page.goto('/settings');

			const rows = page.getByRole('region', { name: 'API keys' }).getByRole('row');
			await expect(rows).toHaveCount(3);
			await expect(rows.nth(1)).toContainText('Grafana');
			await expect(rows.nth(1)).toContainText('2 hours ago');
			await expect(rows.nth(1)).toContainText('Jun 1, 2099');
			await expect(rows.nth(2)).toContainText('Old script');
			await expect(rows.nth(2)).toContainText('Expired');
			await expect(page.getByText('1 of 10 keys in use. Expired keys don’t count.')).toBeVisible();

			await page.getByRole('button', { name: 'Name' }).click();
			await expect(rows.nth(1)).toContainText('Grafana');
			await expect(rows.nth(2)).toContainText('Old script');
			await page.getByRole('button', { name: 'Name' }).click();
			await expect(rows.nth(1)).toContainText('Old script');
		});

		test('deletes a key after asking', async ({ page, api }) => {
			api.apiKeys = [apiKey('k1', 'Grafana'), apiKey('k2', 'Home Assistant')];
			await page.goto('/settings');

			await page.getByRole('button', { name: 'Delete Grafana' }).click();
			const dialog = page.getByRole('dialog', { name: 'Delete “Grafana”?' });
			await dialog.getByRole('button', { name: 'Cancel' }).click();
			expect(api.count('DELETE', '/api/v1/users/@me/api-keys/k1')).toBe(0);

			await page.getByRole('button', { name: 'Delete Grafana' }).click();
			await dialog.getByRole('button', { name: 'Delete key' }).click();

			await expect(dialog).toBeHidden();
			await expect(page.getByText('Key deleted')).toBeVisible();
			const apiKeys = page.getByRole('region', { name: 'API keys' });
			await expect(apiKeys.getByRole('row', { name: /Grafana/ })).toHaveCount(0);
			await expect(apiKeys.getByRole('row', { name: /Home Assistant/ })).toBeVisible();
		});

		test('can’t create more keys at the limit', async ({ page, api }) => {
			api.apiKeyLimit = 2;
			api.apiKeys = [apiKey('k1', 'One'), apiKey('k2', 'Two')];
			await page.goto('/settings');

			await expect(page.getByRole('button', { name: 'Create key' })).toBeDisabled();
			await expect(
				page.getByText('You’ve reached the limit of 2 keys. Delete one to create another.')
			).toBeVisible();
		});

		test('offers to try again when the keys can’t be loaded', async ({ page, api }) => {
			api.override('GET', '/api/v1/users/@me/api-keys', { status: 500, body: problem(500) });
			await page.goto('/settings');

			const apiKeys = page.getByRole('region', { name: 'API keys' });
			await expect(apiKeys.getByText('Couldn’t load your API keys')).toBeVisible();

			api.reset('GET', '/api/v1/users/@me/api-keys');
			await apiKeys.getByRole('button', { name: 'Try again' }).click();
			await expect(apiKeys.getByText('No API keys yet')).toBeVisible();
		});
	});
});
