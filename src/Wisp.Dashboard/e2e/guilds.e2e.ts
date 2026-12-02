import { expect, test } from './fake-api.ts';

test('logged out, it sends you to log in and come back', async ({ page }) => {
	await page.goto('/guilds');

	await expect(page).toHaveURL('/api/v1/auth/login?returnUrl=%2Fguilds');
});

test('an expired Discord login also sends you to log in', async ({ page, api }) => {
	api.logIn();
	api.guildsStatus = 401;

	await page.goto('/guilds');

	await expect(page).toHaveURL('/api/v1/auth/login?returnUrl=%2Fguilds');
});

test('servers are split by whether Wisp is in them', async ({ page, api }) => {
	api.logIn();
	api.addGuilds(
		{ id: '1', name: 'Late Night Voice', botJoined: true },
		{ id: '2', name: 'Homelab', iconHash: 'abc', botJoined: false },
		{ id: '3', name: 'Big Public Server', manageable: false }
	);

	await page.goto('/guilds');

	const withWisp = page.getByRole('region', { name: 'With Wisp' });
	await expect(withWisp.getByRole('link', { name: 'Late Night Voice' })).toHaveAttribute(
		'href',
		'/guilds/1'
	);
	// no icon - discord-style initials
	await expect(withWisp).toContainText('LNV');

	const withoutWisp = page.getByRole('region', { name: 'Without Wisp' });
	await expect(withoutWisp.getByRole('link', { name: /Homelab/ })).toHaveAttribute(
		'href',
		'/api/v1/auth/invite?guildId=2'
	);

	await expect(page.getByText('Big Public Server')).toHaveCount(0);
	await expect(
		page.getByText("1 server is hidden because you don't own or administer it.")
	).toBeVisible();
});

test('with no servers to manage, it says so', async ({ page, api }) => {
	api.logIn();
	api.addGuilds({ manageable: false }, { manageable: false });

	await page.goto('/guilds');

	await expect(page.getByText("You don't own or administer any servers")).toBeVisible();
	await expect(page.getByText('2 servers are hidden')).toBeVisible();
});

test('search shows up for many servers and filters them', async ({ page, api }) => {
	api.logIn();
	api.addGuilds(
		{ name: 'Homelab', botJoined: true },
		...Array.from({ length: 8 }, (_, i) => ({ name: `Gaming ${i + 1}`, botJoined: true }))
	);
	await page.goto('/guilds');
	const search = page.getByRole('textbox', { name: 'Search servers' });

	await search.fill('home');
	await expect(page.getByRole('link', { name: 'Homelab' })).toBeVisible();
	await expect(page.getByRole('link', { name: /Gaming/ })).toHaveCount(0);

	await search.fill('nothing like this');
	await expect(page.getByText('No servers match "nothing like this".')).toBeVisible();
});

test('a few servers need no search field', async ({ page, api }) => {
	api.logIn();
	api.addGuilds({ botJoined: true }, { botJoined: true });

	await page.goto('/guilds');

	await expect(page.getByRole('textbox', { name: 'Search servers' })).toHaveCount(0);
});

test('adding the bot opens Discord in a new tab and the server moves up on return', async ({
	page,
	context,
	api
}) => {
	api.logIn();
	api.addGuilds({ id: '2', name: 'Homelab', botJoined: false });
	await page.goto('/guilds');

	const [invite] = await Promise.all([
		context.waitForEvent('page'),
		page.getByRole('link', { name: /Homelab/ }).click()
	]);
	expect(new URL(invite.url()).pathname + new URL(invite.url()).search).toBe(
		'/api/v1/auth/invite?guildId=2'
	);

	// wisp joined while the user was on discord's page
	api.guilds[0].botJoined = true;
	await invite.close();
	await page.bringToFront();
	await page.evaluate(() => window.dispatchEvent(new Event('focus')));

	await expect(
		page.getByRole('region', { name: 'With Wisp' }).getByRole('link', { name: 'Homelab' })
	).toBeVisible();
});

test('if the servers fail to load, the error page offers a retry', async ({ page, api }) => {
	api.logIn();
	api.guildsStatus = 500;

	await page.goto('/guilds');

	await expect(page.getByRole('heading', { name: 'Something went wrong' })).toBeVisible();
	await expect(page.getByText("Couldn't load your servers")).toBeVisible();

	api.guildsStatus = 200;
	await page.getByRole('button', { name: 'Try again' }).click();
	await expect(page.getByRole('heading', { name: 'Servers' })).toBeVisible();
});
