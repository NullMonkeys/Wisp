import { daysAgo, guild } from './support/data';
import { expect, test } from './support/fixtures';
import { problem } from './support/mock-api';

test.describe('guild overview', () => {
	test('shows the server with its member trend', async ({ page }) => {
		await page.goto('/guilds/1');

		await expect(page).toHaveTitle('Night Owls | Wisp');
		const main = page.getByRole('main');
		await expect(main.getByRole('heading', { level: 1, name: 'Night Owls' })).toBeVisible();
		await expect(main.getByText('Created March 14, 2021')).toBeVisible();

		await expect(main.locator('[data-slot="chart"]')).toBeVisible();
		await expect(main.getByText('Check back tomorrow')).toHaveCount(0);
	});

	test('asks to come back while there is only one day of members', async ({ page, api }) => {
		// days without a count come back as 0
		api.guildDetails.set(
			'1',
			guild('1', 'Night Owls', {
				memberStats: [
					{ date: daysAgo(2), memberCount: 0 },
					{ date: daysAgo(1), memberCount: 0 },
					{ date: daysAgo(0), memberCount: 42 }
				]
			})
		);
		await page.goto('/guilds/1');

		await expect(
			page.getByText('Wisp counts members once a day. Check back tomorrow to see a trend.')
		).toBeVisible();
		await expect(page.locator('[data-slot="chart"]')).toHaveCount(0);
	});

	test('leaves out the creation date when it is unknown', async ({ page, api }) => {
		api.guildDetails.set('1', guild('1', 'Night Owls', { createdAt: undefined }));
		await page.goto('/guilds/1');

		await expect(page.getByRole('heading', { level: 1, name: 'Night Owls' })).toBeVisible();
		await expect(page.getByText(/^Created /)).toHaveCount(0);
	});

	test('links to Temp Voice', async ({ page }) => {
		await page.goto('/guilds/1');

		await page
			.getByRole('main')
			.getByRole('link', { name: /Temp Voice/ })
			.click();

		await expect(page).toHaveURL('/guilds/1/temp-voice');
		await expect(page.getByRole('heading', { level: 1, name: 'Temp Voice' })).toBeVisible();
	});
});

test.describe('guild sidebar', () => {
	test('lists the features and highlights the current page', async ({ page }) => {
		await page.goto('/guilds/1');

		const nav = page.locator('[data-sidebar="sidebar"]');
		const link = (name: string) => nav.getByRole('link', { name, exact: true });

		await expect(link('Overview')).toHaveAttribute('href', '/guilds/1');
		await expect(link('Temp Voice')).toHaveAttribute('href', '/guilds/1/temp-voice');
		await expect(link('Join Roles')).toHaveAttribute('href', '/guilds/1/join-roles');
		await expect(link('Component Builder')).toHaveAttribute('href', '/guilds/1/component-builder');
		await expect(link('Logs')).toHaveAttribute('href', '/guilds/1/logs');

		await expect(link('Overview')).toHaveAttribute('data-active', 'true');
		await expect(link('Temp Voice')).not.toHaveAttribute('data-active', 'true');

		await link('Join Roles').click();
		await expect(page).toHaveURL('/guilds/1/join-roles');
		await expect(link('Join Roles')).toHaveAttribute('data-active', 'true');
		await expect(link('Overview')).not.toHaveAttribute('data-active', 'true');
	});

	test('switches between servers that have Wisp', async ({ page }) => {
		await page.goto('/guilds/1');

		await page.getByRole('button', { name: 'Night Owls' }).click();
		const menu = page.getByRole('menu');
		await expect(menu.getByRole('menuitem')).toHaveText([
			/Night Owls/,
			/Pixel Pals/,
			/All servers/
		]);
		await expect(menu.getByRole('menuitem', { name: 'Night Owls' })).toHaveAttribute(
			'aria-current',
			'page'
		);

		await menu.getByRole('menuitem', { name: 'Pixel Pals' }).click();

		await expect(page).toHaveURL('/guilds/2');
		await expect(page.getByRole('heading', { level: 1, name: 'Pixel Pals' })).toBeVisible();
	});

	test('goes back to all servers', async ({ page }) => {
		await page.goto('/guilds/1');

		await page.getByRole('button', { name: 'Night Owls' }).click();
		await page.getByRole('menuitem', { name: 'All servers' }).click();

		await expect(page).toHaveURL('/guilds');
		await expect(page.getByRole('heading', { level: 1, name: 'Servers' })).toBeVisible();
	});

	test('shows the user and logs out', async ({ page, api }) => {
		await page.goto('/guilds/1');

		const userButton = page.getByRole('button', { name: /Alex.*@alex/ });
		await expect(userButton).toBeVisible();

		await userButton.click();
		await page.getByRole('menuitem', { name: 'Log out' }).click();

		await expect(page).toHaveURL('/');
		await expect(page.getByRole('banner').getByRole('link', { name: 'Login' })).toBeVisible();
		expect(api.count('POST', '/api/v1/auth/logout')).toBe(1);
	});

	test('goes home from the user menu', async ({ page }) => {
		await page.goto('/guilds/1');

		await page.getByRole('button', { name: /Alex.*@alex/ }).click();
		await page.getByRole('menuitem', { name: 'Home' }).click();

		await expect(page).toHaveURL('/');
	});
});

test.describe('coming soon features', () => {
	const features = [
		{
			path: 'component-builder',
			title: 'Component Builder',
			description: 'Build messages with buttons and menus, and post them through Wisp.'
		}
	];

	for (const { path, title, description } of features) {
		test(`${title} says it is on its way`, async ({ page }) => {
			await page.goto(`/guilds/1/${path}`);

			await expect(page).toHaveTitle(`${title} | Night Owls | Wisp`);
			const main = page.getByRole('main');
			await expect(main.getByRole('heading', { level: 1 })).toHaveText(`${title} Coming soon`);
			await expect(main.getByText(description)).toBeVisible();
			await expect(main.getByText(`${title} is on its way`)).toBeVisible();

			await main.getByRole('link', { name: 'Back to overview' }).click();
			await expect(page).toHaveURL('/guilds/1');
		});
	}
});

test.describe('guild access', () => {
	test('sends a logged-out visitor to log in, coming back to the same page', async ({
		page,
		api
	}) => {
		api.user = null;
		await page.goto('/guilds/1/temp-voice');

		await expect(page).toHaveURL('/api/v1/auth/login?returnUrl=%2Fguilds%2F1%2Ftemp-voice');
		expect(api.count('GET', '/api/v1/guilds/1')).toBe(0);
	});

	test('says when the server does not exist', async ({ page }) => {
		await page.goto('/guilds/404');

		await expect(page).toHaveTitle('Page not found | Wisp');
		await expect(page.getByRole('img', { name: 'Error 404' })).toBeVisible();
	});

	test('says the server is not found once Wisp was removed from it', async ({ page, api }) => {
		await page.goto('/guilds/1/join-roles');
		await expect(page.getByRole('heading', { name: 'Join Roles', level: 1 })).toBeVisible();

		api.override('GET', '/api/v1/guilds/1', { status: 404 });
		await page.reload();

		await expect(page).toHaveTitle('Page not found | Wisp');
		await expect(page.getByRole('img', { name: 'Error 404' })).toBeVisible();
	});

	test('shows an error when the user may not manage the server', async ({ page, api }) => {
		api.override('GET', '/api/v1/guilds/1', { status: 403, body: problem(403) });
		await page.goto('/guilds/1');

		await expect(page).toHaveTitle('Something went wrong | Wisp');
		await expect(page.getByRole('img', { name: 'Error 403' })).toBeVisible();
		await expect(page.getByRole('button', { name: 'Try again' })).toBeVisible();
	});
});
