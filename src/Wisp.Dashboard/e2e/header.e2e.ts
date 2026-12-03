import { appIsReady, expect, test } from './fake-api.ts';

test('the user menu shows the user and each shortcut', async ({ page, api }) => {
	api.logIn({ global_name: 'Alice' });
	await page.goto('/');

	await page.getByRole('banner').getByRole('button', { name: /Alice/ }).click();

	const menu = page.getByRole('menu');
	await expect(menu.getByRole('menuitem', { name: /Dashboard/ })).toContainText('G');
	await expect(menu.getByRole('menuitem', { name: /Mode/ })).toContainText('T');
	await expect(menu.getByRole('menuitem', { name: /Log Out/ })).toContainText('⇧Q');
});

test('T switches the theme, and it stays after a reload', async ({ page }) => {
	await page.emulateMedia({ colorScheme: 'light' });
	await page.goto('/');
	await appIsReady(page);
	const html = page.locator('html');
	await expect(html).not.toHaveClass(/dark/);

	await page.keyboard.press('t');
	await expect(html).toHaveClass(/dark/);

	await page.reload();
	await expect(html).toHaveClass(/dark/);
});

test('G opens the servers page when logged in', async ({ page, api }) => {
	api.logIn();
	await page.goto('/');
	await appIsReady(page);

	await page.keyboard.press('g');

	await expect(page).toHaveURL('/guilds');
	await expect(page.getByRole('banner')).toBeVisible();
	await expect(page.getByRole('contentinfo')).toHaveCount(0);
});

test('G does nothing when logged out', async ({ page }) => {
	await page.goto('/');
	await appIsReady(page);

	await page.keyboard.press('g');

	await expect(page).toHaveURL('/');
});

test('Shift+Q logs out and goes home', async ({ page, api }) => {
	api.logIn();
	await page.goto('/guilds');
	await appIsReady(page);

	await page.keyboard.press('Shift+KeyQ');

	await expect(page).toHaveURL('/');
	await expect(page.getByRole('banner').getByRole('link', { name: 'Login' })).toBeVisible();
	expect(api.visitsTo('/api/v1/auth/logout')).toHaveLength(1);
});

test('logging out from the menu works the same', async ({ page, api }) => {
	api.logIn({ global_name: 'Alice' });
	await page.goto('/');

	await page.getByRole('banner').getByRole('button', { name: /Alice/ }).click();
	await page.getByRole('menuitem', { name: /Log Out/ }).click();

	await expect(page.getByRole('banner').getByRole('link', { name: 'Login' })).toBeVisible();
	expect(api.visitsTo('/api/v1/auth/logout')).toHaveLength(1);
});

test('shortcuts are ignored while typing', async ({ page, api }) => {
	api.logIn();
	// enough servers for the search field to show up
	api.addGuilds(...Array.from({ length: 9 }, () => ({ botJoined: true })));
	await page.goto('/guilds');
	await appIsReady(page);
	const search = page.getByRole('textbox', { name: 'Search servers' });

	await search.pressSequentially('tq');

	// both letters went into the field, and neither ran its shortcut
	await expect(search).toHaveValue('tq');
	await expect(page.locator('html')).not.toHaveClass(/dark/);
	await expect(page).toHaveURL('/guilds');
	expect(api.visitsTo('/api/v1/auth/logout')).toHaveLength(0);
});

test('a bar shows at the top while a slow page loads', async ({ page, api }) => {
	api.logIn();
	api.guildsDelay = 1000;
	await page.goto('/');
	await appIsReady(page);
	const bar = page.getByRole('progressbar', { name: 'Loading page' });

	await page.keyboard.press('g');

	await expect(bar).toBeVisible();
	await expect(page).toHaveURL('/guilds');
	await expect(bar).toHaveCount(0);
});

test('no bar for a page that loads at once', async ({ page, api }) => {
	api.logIn();
	await page.goto('/');
	await appIsReady(page);
	const bar = page.getByRole('progressbar', { name: 'Loading page' });

	await page.keyboard.press('g');

	await expect(page).toHaveURL('/guilds');
	await expect(bar).toHaveCount(0);
});
