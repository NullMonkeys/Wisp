import type { Page } from '@playwright/test';
import { guildChannels, member, tempChannel, tempVoiceConfig } from './support/data';
import { expect, test } from './support/fixtures';
import { problem } from './support/mock-api';

const CONFIG = '/api/v1/guilds/1/temp-voice';

const alex = member('201', 'Alex');
const mia = member('202', 'Mia');
const sam = member('203', 'Sam');

const card = (page: Page, title: string) =>
	page
		.locator('[data-slot="card"]')
		.filter({ has: page.locator('[data-slot="card-title"]', { hasText: title }) });

/** the rows of the channel list; member chips are list items too, but hold no list of their own */
const channelRows = (page: Page) =>
	card(page, 'Temp channels')
		.getByRole('listitem')
		.filter({ has: page.getByRole('list', { name: 'Members' }) });

const membersOf = (page: Page, channelName: string) =>
	channelRows(page)
		.filter({ hasText: channelName })
		.getByRole('list', { name: 'Members' })
		.getByRole('listitem');

const toast = (page: Page) => page.locator('[data-sonner-toast]');
const onOff = (page: Page) => page.getByRole('switch');

test.describe('enabled', () => {
	test('shows the hub and where it lives', async ({ page }) => {
		await page.goto('/guilds/1/temp-voice');

		await expect(page).toHaveTitle('Temp Voice | Night Owls | Wisp');
		await expect(onOff(page)).toBeChecked();
		await expect(page.getByText('On', { exact: true })).toBeVisible();

		const hub = card(page, 'Hub');
		await expect(hub.getByRole('definition')).toHaveText(['[+] Create channel', 'Temp Voice']);
		await expect(hub.getByRole('link', { name: 'Open in Discord' })).toHaveAttribute(
			'href',
			'https://discord.com/channels/1/900'
		);
		await expect(hub.getByText('Updated Jan 5')).toBeVisible();
		await expect(hub.getByRole('button', { name: 'Recreate hub' })).toHaveCount(0);
	});

	test('shows placeholders until the live channels arrive', async ({ page, api }) => {
		await page.goto('/guilds/1/temp-voice');

		const channels = card(page, 'Temp channels');
		await expect(channels.getByText('Connecting…')).toBeVisible();
		await expect(channels.getByRole('list', { name: 'Loading channels' })).toHaveAttribute(
			'aria-busy',
			'true'
		);
		await expect(card(page, 'Channels in use').locator('[data-slot="skeleton"]')).toBeVisible();

		await api.sendEvent('1', {
			type: 'snapshot',
			config: tempVoiceConfig(),
			channels: []
		});

		await expect(channels.getByText('Live')).toBeVisible();
		await expect(channels.getByRole('list', { name: 'Loading channels' })).toHaveCount(0);
		await expect(channels.getByText('No temp channels right now')).toBeVisible();
		await expect(card(page, 'Channels in use')).toContainText('0');
		await expect(card(page, 'Channels in use')).toContainText('None open');
		await expect(card(page, 'Members talking')).toContainText('Nobody yet');
	});

	test('lists the live channels, oldest first, with who is in them', async ({ page, api }) => {
		api.liveChannels.set('1', [
			tempChannel('301', 'Gaming', [sam], { minutesAgo: 5 }),
			tempChannel('302', 'Late night', [mia, alex], { minutesAgo: 90, ownerId: alex.id }),
			tempChannel('303', 'Study', [], { minutesAgo: 120 }),
			tempChannel('304', 'Fresh', [], { minutesAgo: 0 })
		]);
		await page.goto('/guilds/1/temp-voice');

		await expect(card(page, 'Temp channels').getByText('Live')).toBeVisible();
		await expect(channelRows(page)).toHaveText([
			/Study\s+2 h\s*$/,
			/Late night\s*1 h 30 min/,
			/Gaming\s*5 min/,
			/Fresh\s*Just now/
		]);

		await expect(membersOf(page, 'Late night')).toHaveText([/\bMia\b/, /\bAlex\b/]);
		await expect(
			membersOf(page, 'Late night').filter({ hasText: 'Alex' }).getByLabel('Owner')
		).toBeVisible();
		await expect(
			membersOf(page, 'Late night').filter({ hasText: 'Mia' }).getByLabel('Owner')
		).toHaveCount(0);

		await expect(card(page, 'Channels in use')).toContainText('4');
		await expect(card(page, 'Channels in use')).toContainText('Busiest: Late night (2)');
		await expect(card(page, 'Members talking')).toContainText('3');
		await expect(card(page, 'Members talking').locator('[title]')).toHaveCount(3);
	});

	test('shows at most six avatars of the members talking', async ({ page, api }) => {
		const members = Array.from({ length: 9 }, (_, i) => member(String(400 + i), `M${i}`));
		api.liveChannels.set('1', [tempChannel('301', 'Party', members)]);
		await page.goto('/guilds/1/temp-voice');

		const talking = card(page, 'Members talking');
		await expect(talking).toContainText('9');
		await expect(talking.locator('[title]')).toHaveCount(6);
		await expect(talking.getByText('+3 more')).toBeVisible();
	});

	test('keeps up with changes in Discord as they happen', async ({ page, api }) => {
		api.liveChannels.set('1', [tempChannel('301', 'Gaming', [alex])]);
		await page.goto('/guilds/1/temp-voice');
		await expect(channelRows(page)).toHaveCount(1);

		await api.sendEvent('1', {
			type: 'channel.created',
			channel: tempChannel('302', 'Chill', [mia], { minutesAgo: 0 })
		});
		await expect(channelRows(page)).toHaveText([/Gaming/, /Chill/]);
		await expect(card(page, 'Channels in use')).toContainText('2');

		await api.sendEvent('1', { type: 'member.joined', channelId: '301', member: sam });
		await expect(membersOf(page, 'Gaming')).toHaveText([/\bAlex\b/, /\bSam\b/]);
		await expect(card(page, 'Members talking')).toContainText('3');
		await expect(card(page, 'Channels in use')).toContainText('Busiest: Gaming (2)');

		await api.sendEvent('1', { type: 'channel.updated', channelId: '301', name: 'Ranked' });
		await expect(channelRows(page)).toHaveText([/Ranked/, /Chill/]);

		// Mia moves over
		await api.sendEvent(
			'1',
			{ type: 'member.left', channelId: '302', userId: mia.id },
			{ type: 'member.joined', channelId: '301', member: mia }
		);
		await expect(membersOf(page, 'Ranked')).toHaveText([/\bAlex\b/, /\bSam\b/, /\bMia\b/]);
		await expect(membersOf(page, 'Chill')).toHaveCount(0);

		await api.sendEvent(
			'1',
			{ type: 'channel.deleted', channelId: '302' },
			{ type: 'channel.deleted', channelId: '301' }
		);
		await expect(channelRows(page)).toHaveCount(0);
		await expect(page.getByText('No temp channels right now')).toBeVisible();
		await expect(card(page, 'Members talking')).toContainText('Nobody yet');
	});

	test('shows who is muted, deafened or streaming, as it changes', async ({ page, api }) => {
		api.liveChannels.set('1', [
			tempChannel('301', 'Gaming', [
				alex,
				member(mia.id, mia.name, { muted: true }),
				member(sam.id, sam.name, { muted: true, deafened: true, streaming: true })
			])
		]);
		await page.goto('/guilds/1/temp-voice');

		const row = (name: string) => membersOf(page, 'Gaming').filter({ hasText: name });
		await expect(row('Mia').getByLabel('Muted')).toBeVisible();
		await expect(row('Sam').getByLabel('Deafened')).toBeVisible();
		await expect(row('Sam').getByLabel('Streaming')).toBeVisible();
		await expect(row('Sam').getByLabel('Muted')).toHaveCount(0);
		await expect(row('Alex').getByLabel(/Muted|Deafened|Streaming/)).toHaveCount(0);

		await api.sendEvent(
			'1',
			{
				type: 'member.updated',
				channelId: '301',
				member: member(alex.id, alex.name, { streaming: true })
			},
			{ type: 'member.updated', channelId: '301', member: mia }
		);
		await expect(row('Alex').getByLabel('Streaming')).toBeVisible();
		await expect(row('Mia').getByLabel('Muted')).toHaveCount(0);
	});

	test('reconnects when the stream drops, and reloads the settings', async ({ page, api }) => {
		api.liveChannels.set('1', [tempChannel('301', 'Gaming', [alex])]);
		await page.goto('/guilds/1/temp-voice');
		const status = card(page, 'Temp channels').locator('[data-slot="badge"]');
		await expect(status).toHaveText('Live');
		const configLoads = api.count('GET', CONFIG);

		// a channel was made while we were away, and the hub got renamed
		api.liveChannels.set('1', [
			tempChannel('301', 'Gaming', [alex]),
			tempChannel('302', 'Chill', [mia])
		]);
		api.channels.set('1', guildChannels({ hub: 'Join to talk' }));
		await api.closeStream('1');

		await expect(status).toHaveText('Reconnecting…');
		// what was there stays on screen meanwhile
		await expect(channelRows(page)).toHaveCount(1);

		await expect(status).toHaveText('Live');
		await expect(channelRows(page)).toHaveText([/Gaming/, /Chill/]);
		await expect(card(page, 'Hub').getByText('Join to talk')).toBeVisible();
		expect(api.count('GET', CONFIG)).toBe(configLoads + 1);
		expect(api.streamConnections.length).toBeGreaterThanOrEqual(2);
	});

	test('gives up on the live view when the API refuses it', async ({ page, api }) => {
		api.streamStatus.set('1', 403);
		await page.goto('/guilds/1/temp-voice');

		const channels = card(page, 'Temp channels');
		await expect(channels.getByText('Offline')).toBeVisible();
		await expect(channels.getByText('Couldn’t load live channels')).toBeVisible();
		await expect(channels.getByText('Reload the page to try again.')).toBeVisible();
		await expect(card(page, 'Channels in use')).toContainText('–');
		await expect(card(page, 'Channels in use').locator('[data-slot="skeleton"]')).toHaveCount(0);

		// the hub card doesn't depend on the stream
		await expect(card(page, 'Hub').getByText('[+] Create channel')).toBeVisible();
	});

	test('reloads the settings when another admin changes them', async ({ page, api }) => {
		api.liveChannels.set('1', []);
		await page.goto('/guilds/1/temp-voice');
		await expect(card(page, 'Temp channels').getByText('Live')).toBeVisible();

		api.tempVoice.set('1', tempVoiceConfig({ enabled: false, channelId: null, categoryId: null }));
		await api.sendEvent('1', {
			type: 'config.updated',
			config: { guildId: '1', enabled: false }
		});

		await expect(page.getByRole('heading', { name: 'Temp Voice is off' })).toBeVisible();
		await expect(onOff(page)).not.toBeChecked();
	});

	// reloading the page data must not restart the stream (or flash the placeholders)
	test('stays connected while the settings reload', async ({ page, api }) => {
		api.liveChannels.set('1', [tempChannel('301', 'Gaming', [alex])]);
		await page.goto('/guilds/1/temp-voice');
		await expect(channelRows(page)).toHaveCount(1);
		const configLoads = api.count('GET', CONFIG);

		await api.sendEvent('1', {
			type: 'config.updated',
			config: tempVoiceConfig()
		});
		await expect.poll(() => api.count('GET', CONFIG)).toBe(configLoads + 1);
		await page.waitForTimeout(500);

		expect(api.streamConnections).toEqual(['1']);
	});
});

test.describe('hub', () => {
	test('offers to recreate a hub that is gone from Discord', async ({ page, api }) => {
		api.channels.set('1', guildChannels({ hub: null, category: null }));
		await page.goto('/guilds/1/temp-voice');

		const hub = card(page, 'Hub');
		await expect(hub.getByRole('definition')).toHaveText(['Not found', 'Not found']);
		await expect(hub.getByText('If it was deleted, recreate the hub.')).toBeVisible();
		await expect(hub.getByRole('link', { name: 'Open in Discord' })).toHaveCount(0);

		const release = api.hold('PUT', CONFIG);
		await hub.getByRole('button', { name: 'Recreate hub' }).click();
		await expect(hub.getByRole('button', { name: 'Recreate hub' })).toBeDisabled();
		release();

		await expect(toast(page)).toHaveText(/Temp Voice is on/);
		await expect(hub.getByRole('definition')).toHaveText(['[+] Create channel', 'Temp Voice']);
		expect(api.requests('PUT', CONFIG).map((r) => r.body)).toEqual([{ enabled: true }]);
	});

	test('flags only the channel that is missing', async ({ page, api }) => {
		api.channels.set('1', guildChannels({ hub: null }));
		await page.goto('/guilds/1/temp-voice');

		await expect(card(page, 'Hub').getByRole('definition')).toHaveText(['Not found', 'Temp Voice']);
	});

	test('waits for Discord’s channel list to catch up after a change', async ({ page, api }) => {
		// changed just now, so the cached channel list can't have the new hub yet
		api.tempVoice.set(
			'1',
			tempVoiceConfig({ updatedAt: new Date(Date.now() - 117_000).toISOString() })
		);
		api.channels.set('1', guildChannels({ hub: null, category: null }));
		await page.goto('/guilds/1/temp-voice');

		const hub = card(page, 'Hub');
		await expect(hub.getByRole('definition')).toHaveText(['Syncing…', 'Syncing…']);
		await expect(hub.getByText('new channels can take a moment to show up')).toBeVisible();
		await expect(hub.getByRole('button', { name: 'Recreate hub' })).toHaveCount(0);

		// once the cache expires, the page reloads the list by itself
		api.channels.set('1', guildChannels());
		await expect(hub.getByRole('definition')).toHaveText(['[+] Create channel', 'Temp Voice'], {
			timeout: 10_000
		});
	});

	test('says when a channel is still missing after the wait', async ({ page, api }) => {
		api.tempVoice.set(
			'1',
			tempVoiceConfig({ updatedAt: new Date(Date.now() - 118_000).toISOString() })
		);
		api.channels.set('1', guildChannels({ hub: null }));
		await page.goto('/guilds/1/temp-voice');

		const hub = card(page, 'Hub');
		await expect(hub.getByRole('definition').first()).toHaveText('Syncing…');
		await expect(hub.getByRole('definition').first()).toHaveText('Not found', { timeout: 10_000 });
		await expect(hub.getByRole('button', { name: 'Recreate hub' })).toBeVisible();
	});

	test('still works without Discord’s channel list', async ({ page, api }) => {
		api.override('GET', '/api/v1/guilds/1/channels', { status: 500, body: problem(500) });
		await page.goto('/guilds/1/temp-voice');

		const hub = card(page, 'Hub');
		await expect(hub.getByRole('definition')).toHaveText(['Unknown channel', 'Unknown channel']);
		await expect(hub.getByRole('link', { name: 'Open in Discord' })).toBeVisible();
	});
});

test.describe('turning on', () => {
	test('explains the feature while it is off', async ({ page }) => {
		await page.goto('/guilds/2/temp-voice');

		await expect(onOff(page)).not.toBeChecked();
		await expect(page.getByText('Off', { exact: true })).toBeVisible();
		await expect(page.getByRole('heading', { name: 'Temp Voice is off' })).toBeVisible();
		await expect(page.getByRole('main').getByRole('list').last().getByRole('listitem')).toHaveText([
			/Wisp adds a Temp Voice category/,
			/A member joins the hub/,
			/When the last person leaves/
		]);
		await expect(card(page, 'Hub')).toHaveCount(0);
	});

	test('turns on from the card', async ({ page, api }) => {
		await page.goto('/guilds/2/temp-voice');

		const release = api.hold('PUT', '/api/v1/guilds/2/temp-voice');
		await page.getByRole('button', { name: 'Enable' }).click();

		// the switch shows where it's headed while the request runs
		await expect(onOff(page)).toBeChecked();
		await expect(onOff(page)).toBeDisabled();
		await expect(page.getByRole('button', { name: 'Enable' })).toBeDisabled();
		release();

		await expect(toast(page)).toHaveText(/Temp Voice is on/);
		await expect(card(page, 'Hub').getByRole('definition')).toHaveText([
			'[+] Create channel',
			'Temp Voice'
		]);
		await expect(onOff(page)).toBeEnabled();
		expect(api.requests('PUT', '/api/v1/guilds/2/temp-voice').map((r) => r.body)).toEqual([
			{ enabled: true }
		]);
	});

	test('turns on with the switch, without asking', async ({ page, api }) => {
		await page.goto('/guilds/2/temp-voice');

		await onOff(page).click();

		await expect(toast(page)).toHaveText(/Temp Voice is on/);
		await expect(onOff(page)).toBeChecked();
		await expect(page.getByRole('dialog')).toHaveCount(0);
		expect(api.count('PUT', '/api/v1/guilds/2/temp-voice')).toBe(1);
	});

	test('says why it could not turn on', async ({ page, api }) => {
		api.override('PUT', '/api/v1/guilds/2/temp-voice', {
			status: 400,
			body: problem(400, 'Wisp is missing the Manage Channels permission.')
		});
		await page.goto('/guilds/2/temp-voice');

		await page.getByRole('button', { name: 'Enable' }).click();

		await expect(toast(page)).toContainText("Couldn't turn on Temp Voice");
		await expect(toast(page)).toContainText('Wisp is missing the Manage Channels permission.');
		await expect(onOff(page)).not.toBeChecked();
		await expect(page.getByRole('button', { name: 'Enable' })).toBeEnabled();
	});
});

test.describe('turning off', () => {
	test.beforeEach(({ api }) => {
		api.liveChannels.set('1', [
			tempChannel('301', 'Gaming', [alex, mia]),
			tempChannel('302', 'Chill', [sam])
		]);
	});

	test('asks first, saying what will be deleted', async ({ page, api }) => {
		await page.goto('/guilds/1/temp-voice');
		await expect(channelRows(page)).toHaveCount(2);

		await onOff(page).click();

		const dialog = page.getByRole('dialog', { name: 'Turn off Temp Voice?' });
		await expect(dialog).toContainText(
			'Wisp will delete the hub, its category and all 2 temp channels.'
		);
		await expect(dialog).toContainText('3 members in them will be disconnected.');
		await expect(onOff(page)).toBeChecked();

		await dialog.getByRole('button', { name: 'Cancel' }).click();

		await expect(dialog).toBeHidden();
		await expect(onOff(page)).toBeChecked();
		expect(api.count('PUT', CONFIG)).toBe(0);
	});

	test('turns off once confirmed', async ({ page, api }) => {
		await page.goto('/guilds/1/temp-voice');
		await onOff(page).click();
		const dialog = page.getByRole('dialog', { name: 'Turn off Temp Voice?' });

		const release = api.hold('PUT', CONFIG);
		await dialog.getByRole('button', { name: 'Turn off' }).click();

		await expect(dialog.getByRole('button', { name: 'Turn off' })).toBeDisabled();
		await expect(dialog.getByRole('button', { name: 'Cancel' })).toBeDisabled();
		// it can't be dismissed while it's turning off
		await page.keyboard.press('Escape');
		await expect(dialog).toBeVisible();
		release();

		await expect(dialog).toBeHidden();
		await expect(toast(page)).toHaveText(/Temp Voice is off/);
		await expect(page.getByRole('heading', { name: 'Temp Voice is off' })).toBeVisible();
		await expect(onOff(page)).not.toBeChecked();
		expect(api.requests('PUT', CONFIG).map((r) => r.body)).toEqual([{ enabled: false }]);
	});

	test('keeps the dialog open when it could not turn off', async ({ page, api }) => {
		api.override('PUT', CONFIG, { status: 500, body: problem(500) });
		await page.goto('/guilds/1/temp-voice');

		await onOff(page).click();
		const dialog = page.getByRole('dialog', { name: 'Turn off Temp Voice?' });
		await dialog.getByRole('button', { name: 'Turn off' }).click();

		await expect(toast(page)).toContainText("Couldn't turn off Temp Voice");
		await expect(toast(page)).toContainText('Try again in a moment.');
		await expect(dialog).toBeVisible();
		await expect(dialog.getByRole('button', { name: 'Turn off' })).toBeEnabled();
		await expect(onOff(page)).toBeChecked();
	});

	test('words it for a single empty channel', async ({ page, api }) => {
		api.liveChannels.set('1', [tempChannel('301', 'Gaming', [])]);
		await page.goto('/guilds/1/temp-voice');
		await expect(channelRows(page)).toHaveCount(1);

		await onOff(page).click();

		const dialog = page.getByRole('dialog', { name: 'Turn off Temp Voice?' });
		await expect(dialog).toContainText('all 1 temp channel.');
		await expect(dialog).not.toContainText('disconnected');
	});

	test('warns about every channel when the live view is unavailable', async ({ page, api }) => {
		api.streamStatus.set('1', 403);
		await page.goto('/guilds/1/temp-voice');
		await expect(card(page, 'Temp channels').getByText('Offline')).toBeVisible();

		await onOff(page).click();

		const dialog = page.getByRole('dialog', { name: 'Turn off Temp Voice?' });
		await expect(dialog).toContainText('every temp channel.');
		await expect(dialog).toContainText('Anyone in those channels will be disconnected.');
	});
});

test('shows an error when the settings can’t be loaded', async ({ page, api }) => {
	api.override('GET', CONFIG, { status: 500, body: problem(500) });
	await page.goto('/guilds/1/temp-voice');

	await expect(page.getByRole('img', { name: 'Error 500' })).toBeVisible();
	await expect(page.getByText("Couldn't load Temp Voice settings")).toBeVisible();
});
