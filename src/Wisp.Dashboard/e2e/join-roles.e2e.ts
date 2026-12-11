import type { Page } from '@playwright/test';
import { joinRolesConfig } from './support/data';
import { expect, test } from './support/fixtures';
import { problem } from './support/mock-api';

const CONFIG = '/api/v1/guilds/1/join-roles';

const picker = (page: Page) =>
	page
		.locator('[data-slot="card"]')
		.filter({ has: page.locator('[data-slot="card-title"]', { hasText: 'Roles to give' }) });

const role = (page: Page, name: string) => page.getByRole('checkbox', { name, exact: true });
const row = (page: Page, name: string) =>
	picker(page)
		.getByRole('listitem')
		.filter({ has: role(page, name) });
const toast = (page: Page) => page.locator('[data-sonner-toast]');
const onOff = (page: Page) => page.getByRole('switch');

test.describe('enabled', () => {
	test('lists the roles the way Discord orders them', async ({ page }) => {
		await page.goto('/guilds/1/join-roles');

		await expect(page).toHaveTitle('Join Roles | Night Owls | Wisp');
		await expect(onOff(page)).toBeChecked();
		const names = await picker(page)
			.getByRole('checkbox')
			.evaluateAll((boxes) => boxes.map((b) => b.getAttribute('aria-label')));
		expect(names).toEqual(['Admin', 'Wisp', 'Member', 'Newcomer', 'Server Booster']);
		await expect(role(page, 'Member')).toBeChecked();
		await expect(picker(page).getByText('1/25 picked')).toBeVisible();
	});

	test('only lets you pick roles Wisp can give', async ({ page }) => {
		await page.goto('/guilds/1/join-roles');

		await expect(role(page, 'Admin')).toBeDisabled();
		await expect(role(page, 'Wisp')).toBeDisabled();
		await expect(role(page, 'Server Booster')).toBeDisabled();
		await expect(role(page, 'Newcomer')).toBeEnabled();

		await expect(row(page, 'Admin')).toContainText('Not below Wisp’s role');
		await expect(row(page, 'Wisp')).toContainText('Wisp’s highest role');
		await expect(row(page, 'Server Booster')).toContainText('Managed by an integration');
		await expect(picker(page).getByText('WISP CAN GIVE THE ROLES BELOW')).toBeVisible();
	});

	test('warns about the role hierarchy and other bots', async ({ page }) => {
		await page.goto('/guilds/1/join-roles');

		const alerts = page.getByRole('alert');
		await expect(alerts.filter({ hasText: 'Wisp’s role must be higher' })).toContainText(
			'below its highest role, Wisp.'
		);
		await expect(alerts.filter({ hasText: 'Use one bot for join roles' })).toContainText(
			'single update'
		);
	});

	test('saves the picked roles', async ({ page, api }) => {
		await page.goto('/guilds/1/join-roles');

		await expect(page.getByRole('button', { name: 'Save' })).toHaveCount(0);
		await role(page, 'Newcomer').click();
		await page.getByRole('button', { name: 'Save' }).click();

		await expect(toast(page)).toHaveText(/Join roles saved/);
		await expect(page.getByRole('button', { name: 'Save' })).toHaveCount(0);
		await expect(role(page, 'Newcomer')).toBeChecked();
		expect(api.requests('PUT', CONFIG).map((r) => r.body)).toEqual([
			{ enabled: true, roleIds: ['802', '803'] }
		]);
	});

	test('can throw away unsaved changes', async ({ page, api }) => {
		await page.goto('/guilds/1/join-roles');

		await role(page, 'Member').click();
		await role(page, 'Newcomer').click();
		await page.getByRole('button', { name: 'Reset' }).click();

		await expect(role(page, 'Member')).toBeChecked();
		await expect(role(page, 'Newcomer')).not.toBeChecked();
		await expect(page.getByRole('button', { name: 'Save' })).toHaveCount(0);
		expect(api.count('PUT', CONFIG)).toBe(0);
	});

	test('points out a picked role that is no longer below Wisp', async ({ page, api }) => {
		api.joinRoles.set('1', joinRolesConfig({ roleIds: ['802', '801'] }));
		await page.goto('/guilds/1/join-roles');

		await expect(
			page.getByRole('alert').filter({ hasText: 'Wisp’s role must be higher' })
		).toContainText('1 picked role is not below Wisp’s role anymore');
		await expect(role(page, 'Admin')).toBeChecked();
		await expect(role(page, 'Admin')).toBeEnabled();

		await role(page, 'Newcomer').click();
		await expect(page.getByRole('button', { name: 'Save' })).toBeDisabled();
		await expect(
			picker(page).getByText('Remove roles Wisp can’t give before saving.')
		).toBeVisible();

		await role(page, 'Admin').click();
		await page.getByRole('button', { name: 'Save' }).click();

		await expect(toast(page)).toHaveText(/Join roles saved/);
		expect(api.requests('PUT', CONFIG).map((r) => r.body)).toEqual([
			{ enabled: true, roleIds: ['802', '803'] }
		]);
	});

	test('says which role the API refused', async ({ page, api }) => {
		api.override('PUT', CONFIG, {
			status: 400,
			body: {
				...problem(400),
				errors: [{ name: 'roleIds[1]', reason: 'This role is not below Wisp’s highest role.' }]
			}
		});
		await page.goto('/guilds/1/join-roles');

		await role(page, 'Newcomer').click();
		await page.getByRole('button', { name: 'Save' }).click();

		await expect(toast(page)).toContainText("Couldn't save join roles");
		await expect(toast(page)).toContainText(
			'Newcomer: This role is not below Wisp’s highest role.'
		);
		await expect(role(page, 'Newcomer')).toBeChecked();
		await expect(page.getByRole('button', { name: 'Save' })).toBeEnabled();
	});

	test('turns off with the switch, keeping the roles', async ({ page, api }) => {
		await page.goto('/guilds/1/join-roles');

		await onOff(page).click();

		await expect(toast(page)).toHaveText(/Join Roles is off/);
		await expect(onOff(page)).not.toBeChecked();
		await expect(page.getByRole('heading', { name: 'Join Roles is off' })).toBeVisible();
		expect(api.requests('PUT', CONFIG).map((r) => r.body)).toEqual([
			{ enabled: false, roleIds: ['802'] }
		]);
	});

	test('offers to try again when the roles could not be loaded', async ({ page, api }) => {
		api.override('GET', '/api/v1/guilds/1/roles', { status: 500, body: problem(500) });
		await page.goto('/guilds/1/join-roles');

		await expect(picker(page).getByText('Couldn’t load your server’s roles')).toBeVisible();

		api.reset('GET', '/api/v1/guilds/1/roles');
		await picker(page).getByRole('button', { name: 'Try again' }).click();

		await expect(role(page, 'Member')).toBeChecked();
	});
});

test.describe('turning on', () => {
	test('explains the feature while it is off', async ({ page }) => {
		await page.goto('/guilds/2/join-roles');

		await expect(onOff(page)).not.toBeChecked();
		await expect(page.getByRole('heading', { name: 'Join Roles is off' })).toBeVisible();
		await expect(page.getByRole('main').getByRole('list').last().getByRole('listitem')).toHaveText([
			/Pick the roles/,
			/A member joins/,
			/Wisp gives them all the picked roles at once/
		]);
		await expect(page.getByRole('alert')).toHaveCount(0);
		await expect(picker(page)).toHaveCount(0);
	});

	test('turns on from the card', async ({ page, api }) => {
		await page.goto('/guilds/2/join-roles');

		const release = api.hold('PUT', '/api/v1/guilds/2/join-roles');
		await page.getByRole('button', { name: 'Enable' }).click();

		await expect(onOff(page)).toBeChecked();
		await expect(onOff(page)).toBeDisabled();
		release();

		await expect(toast(page)).toHaveText(/Join Roles is on/);
		await expect(picker(page)).toBeVisible();
		await expect(page.getByRole('alert')).toHaveCount(2);
		await expect(picker(page).getByText('0/25 picked')).toBeVisible();
		expect(api.requests('PUT', '/api/v1/guilds/2/join-roles').map((r) => r.body)).toEqual([
			{ enabled: true, roleIds: [] }
		]);
	});

	test('says why it could not turn on', async ({ page, api }) => {
		api.override('PUT', '/api/v1/guilds/2/join-roles', {
			status: 500,
			body: problem(500, 'Internal server error')
		});
		await page.goto('/guilds/2/join-roles');

		await page.getByRole('button', { name: 'Enable' }).click();

		await expect(toast(page)).toContainText("Couldn't turn on Join Roles");
		await expect(toast(page)).toContainText('Internal server error');
		await expect(onOff(page)).not.toBeChecked();
	});
});
