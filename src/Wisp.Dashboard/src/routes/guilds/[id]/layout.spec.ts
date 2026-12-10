import { beforeEach, describe, expect, it, vi } from 'vitest';
import { httpErrorOf, loadEvent, redirectOf } from '#lib/testing/kit.ts';

const { getCurrentUserGuilds, getGuild } = vi.hoisted(() => ({
	getCurrentUserGuilds: vi.fn(),
	getGuild: vi.fn()
}));
vi.mock('#lib/api/v1/sdk.gen.ts', () => ({ getCurrentUserGuilds, getGuild }));
vi.mock('$app/navigation', () => ({ goto: vi.fn() }));

const { load, prerender } = await import('./+layout');

type Event = Parameters<typeof load>[0];

const user = { id: '1', username: 'alex', avatarUrl: 'https://cdn/a.png' };
const guild = { id: 'g1', name: 'Night Owls', memberStats: [] };

describe('guild layout load', () => {
	const fetch = vi.fn<typeof globalThis.fetch>();
	const event = (loggedIn = true) =>
		loadEvent<Event>({
			fetch,
			params: { id: 'g1' },
			url: new URL('https://wisp.test/guilds/g1/temp-voice'),
			parent: () => Promise.resolve({ user: loggedIn ? user : undefined })
		});

	beforeEach(() => {
		getGuild.mockReset();
		getCurrentUserGuilds.mockReset();
		getGuild.mockResolvedValue({ data: guild });
		getCurrentUserGuilds.mockResolvedValue({ data: { total: 0, guilds: [] } });
	});

	it('is not prerendered, since guild ids are only known at runtime', () => {
		expect(prerender).toBe(false);
	});

	it('loads the guild and the user', async () => {
		const result = await load(event());

		expect(getGuild).toHaveBeenCalledWith({ fetch, path: { id: 'g1' } });
		expect(result).toMatchObject({ user, guild });
	});

	it('lists only servers the user manages and Wisp is in, for the switcher', async () => {
		getCurrentUserGuilds.mockResolvedValue({
			data: {
				total: 5,
				guilds: [
					{ id: 'a', name: 'A', canManage: true, botJoined: true },
					{ id: 'b', name: 'B', canManage: true, botJoined: false },
					{ id: 'c', name: 'C', canManage: false, botJoined: true },
					{ id: 'd', name: 'D', canManage: true },
					{ id: 'e', name: 'E', canManage: true, botJoined: true }
				]
			}
		});

		const result = await load(event());

		expect(result).toMatchObject({ guilds: [{ id: 'a' }, { id: 'e' }] });
	});

	it('still loads when the server list is unavailable', async () => {
		getCurrentUserGuilds.mockResolvedValue({ data: undefined, error: {} });

		const result = await load(event());

		expect(result).toMatchObject({ guilds: [] });
	});

	it('sends a logged-out visitor to login, back to this page', async () => {
		const redirect = await redirectOf(() => load(event(false)));

		expect(redirect.location).toBe('/api/v1/auth/login?returnUrl=%2Fguilds%2Fg1%2Ftemp-voice');
		expect(getGuild).not.toHaveBeenCalled();
	});

	it.each([403, 404])('fails with the status of the API (%i)', async (status) => {
		getGuild.mockResolvedValue({
			data: undefined,
			error: { status, title: 'Nope' },
			response: new Response(null, { status })
		});

		const error = await httpErrorOf(() => load(event()));

		expect(error.status).toBe(status);
	});

	it('fails with the status of the API when it sends no problem details', async () => {
		getGuild.mockResolvedValue({
			data: undefined,
			error: {},
			response: new Response(null, { status: 404 })
		});

		const error = await httpErrorOf(() => load(event()));

		expect(error.status).toBe(404);
	});

	it('fails with a bad gateway when the API is unreachable', async () => {
		getGuild.mockResolvedValue({ data: undefined, error: {} });

		const error = await httpErrorOf(() => load(event()));

		expect(error.status).toBe(502);
	});
});
