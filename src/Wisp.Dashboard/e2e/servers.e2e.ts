import { userGuild } from './support/data';
import { expect, test } from './support/fixtures';
import { problem } from './support/mock-api';

const GUILDS = '/api/v1/users/@me/guilds';

test.describe('servers page', () => {
	test('splits manageable servers by whether Wisp is in them', async ({ page }) => {
		await page.goto('/guilds');

		await expect(page).toHaveTitle('Servers | Wisp');

		const withWisp = page.getByRole('region', { name: 'With Wisp' });
		await expect(withWisp.getByRole('link')).toHaveText([/Night Owls$/, /Pixel Pals$/]);
		await expect(withWisp.getByRole('link', { name: 'Night Owls' })).toHaveAttribute(
			'href',
			'/guilds/1'
		);

		const withoutWisp = page.getByRole('region', { name: 'Without Wisp' });
		const invite = withoutWisp.getByRole('link', { name: /Book Club/ });
		await expect(invite).toContainText('Add');
		await expect(invite).toHaveAttribute('href', '/api/v1/guilds/3/invite');
		await expect(invite).toHaveAttribute('target', '_blank');

		// not manageable, so only counted
		await expect(page.getByText('Someone Else’s Server')).toHaveCount(0);
		await expect(
			page.getByText("1 server is hidden because you don't own or administer it")
		).toBeVisible();
	});

	test('shows server icons, or their initials when they have none', async ({ page, api }) => {
		api.guilds = [
			userGuild('1', 'Night Owls', { iconUrl: '/favicon.png' }),
			userGuild('2', 'Pixel Pals')
		];
		await page.goto('/guilds');

		const withWisp = page.getByRole('region', { name: 'With Wisp' });
		await expect(withWisp.getByRole('link', { name: 'Night Owls' }).locator('img')).toHaveAttribute(
			'src',
			'/favicon.png'
		);
		await expect(withWisp.getByRole('link', { name: 'Pixel Pals' }).locator('img')).toHaveCount(0);
		await expect(withWisp.getByRole('link', { name: 'Pixel Pals' })).toContainText('PP');
	});

	test('counts every server the user can’t manage', async ({ page, api }) => {
		// the API may know about more servers than it lists
		api.guildsTotal = 7;
		await page.goto('/guilds');

		await expect(
			page.getByText("4 servers are hidden because you don't own or administer them")
		).toBeVisible();
	});

	test('leaves out sections with nothing in them', async ({ page, api }) => {
		api.guilds = [userGuild('1', 'Night Owls')];
		await page.goto('/guilds');

		await expect(page.getByRole('region', { name: 'With Wisp' })).toBeVisible();
		await expect(page.getByRole('region', { name: 'Without Wisp' })).toHaveCount(0);
		await expect(page.getByText(/hidden because/)).toHaveCount(0);
	});

	test('explains when there is nothing to set up', async ({ page, api }) => {
		api.guilds = [userGuild('4', 'Someone Else’s Server', { canManage: false })];
		await page.goto('/guilds');

		await expect(
			page.getByText("You don't own or administer any servers, so there's nothing to set up yet.")
		).toBeVisible();
		await expect(page.getByRole('textbox', { name: 'Search servers' })).toHaveCount(0);
	});

	test('only offers search for more than 8 servers', async ({ page, api }) => {
		api.guilds = Array.from({ length: 8 }, (_, i) => userGuild(String(i + 1), `Server ${i + 1}`));
		await page.goto('/guilds');
		await expect(page.getByRole('region', { name: 'With Wisp' }).getByRole('link')).toHaveCount(8);

		await expect(page.getByRole('textbox', { name: 'Search servers' })).toHaveCount(0);
	});

	test('searches servers by name', async ({ page, api }) => {
		api.guilds = [
			...Array.from({ length: 7 }, (_, i) => userGuild(String(i + 1), `Server ${i + 1}`)),
			userGuild('8', 'Night Owls'),
			userGuild('9', 'Night Market', { botJoined: false })
		];
		await page.goto('/guilds');

		const search = page.getByRole('textbox', { name: 'Search servers' });
		await search.fill('  NIGHT ');

		await expect(page.getByRole('region', { name: 'With Wisp' }).getByRole('link')).toHaveText([
			/Night Owls$/
		]);
		await expect(page.getByRole('region', { name: 'Without Wisp' }).getByRole('link')).toHaveCount(
			1
		);

		await search.fill('owls');
		await expect(page.getByRole('region', { name: 'Without Wisp' })).toHaveCount(0);

		await search.fill('nothing like this');
		await expect(page.getByText('No servers match "nothing like this".')).toBeVisible();

		await search.clear();
		await expect(page.getByRole('region', { name: 'With Wisp' }).getByRole('link')).toHaveCount(8);
	});

	test('refreshes the list after adding Wisp to a server', async ({ page, api, context }) => {
		await page.goto('/guilds');
		await expect(page.getByRole('region', { name: 'Without Wisp' })).toBeVisible();
		const before = api.count('GET', GUILDS);

		const [invitePage] = await Promise.all([
			context.waitForEvent('page'),
			page.getByRole('link', { name: /Book Club/ }).click()
		]);
		await invitePage.close();

		// Wisp joined Book Club while the user was away
		api.guilds = api.guilds.map((g) => (g.id === '3' ? { ...g, botJoined: true } : g));
		await page.evaluate(() => window.dispatchEvent(new Event('focus')));

		await expect(
			page.getByRole('region', { name: 'With Wisp' }).getByRole('link', { name: 'Book Club' })
		).toBeVisible();
		await expect(page.getByRole('region', { name: 'Without Wisp' })).toHaveCount(0);
		expect(api.count('GET', GUILDS)).toBe(before + 1);

		// only once per invite
		await page.evaluate(() => window.dispatchEvent(new Event('focus')));
		await page.waitForTimeout(250);
		expect(api.count('GET', GUILDS)).toBe(before + 1);
	});

	test('does not refresh on focus without an invite', async ({ page, api }) => {
		await page.goto('/guilds');
		await expect(page.getByRole('region', { name: 'With Wisp' })).toBeVisible();
		const before = api.count('GET', GUILDS);

		await page.evaluate(() => window.dispatchEvent(new Event('focus')));
		await page.waitForTimeout(250);

		expect(api.count('GET', GUILDS)).toBe(before);
	});

	test('opens a server', async ({ page }) => {
		await page.goto('/guilds');

		await page.getByRole('link', { name: 'Pixel Pals' }).click();

		await expect(page).toHaveURL('/guilds/2');
		await expect(page.getByRole('heading', { level: 1, name: 'Pixel Pals' })).toBeVisible();
	});
});

test.describe('servers page access', () => {
	test('sends a logged-out visitor to log in, coming back to the servers', async ({
		page,
		api
	}) => {
		api.user = null;
		await page.goto('/guilds');

		await expect(page).toHaveURL('/api/v1/auth/login?returnUrl=%2Fguilds');
		expect(api.count('GET', GUILDS)).toBe(0);
	});

	test('sends the visitor home when the login just failed', async ({ page, api }) => {
		api.user = null;
		await page.goto('/guilds?auth_error=access_denied');

		await expect(page.getByText('Login cancelled')).toBeVisible();
		await expect(page).toHaveURL('/');
	});

	test('logs in again when the session expires', async ({ page, api }) => {
		api.override('GET', GUILDS, { status: 401, body: problem(401) });
		await page.goto('/guilds');

		await expect(page).toHaveURL('/api/v1/auth/login?returnUrl=%2Fguilds');
	});

	test('shows an error when the servers can’t be loaded', async ({ page, api }) => {
		api.override('GET', GUILDS, { status: 500, body: problem(500) });
		await page.goto('/guilds');

		await expect(page).toHaveTitle('Something went wrong | Wisp');
		await expect(page.getByRole('img', { name: 'Error 502' })).toBeVisible();
		await expect(page.getByText("Couldn't load your servers")).toBeVisible();

		api.reset('GET', GUILDS);
		await page.getByRole('button', { name: 'Try again' }).click();
		await expect(page.getByRole('heading', { level: 1, name: 'Servers' })).toBeVisible();
	});
});
