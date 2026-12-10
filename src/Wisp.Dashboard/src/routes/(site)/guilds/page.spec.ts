import { beforeEach, describe, expect, it, vi } from 'vitest';
import { httpErrorOf, loadEvent, redirectOf } from '#lib/testing/kit.ts';

const { getCurrentUserGuilds } = vi.hoisted(() => ({ getCurrentUserGuilds: vi.fn() }));
vi.mock('#lib/api/v1/sdk.gen.ts', () => ({ getCurrentUserGuilds }));
vi.mock('$app/navigation', () => ({ goto: vi.fn() }));

const { load } = await import('./+page');

type Event = Parameters<typeof load>[0];

const user = { id: '1', username: 'alex', avatarUrl: 'https://cdn/a.png' };
const guilds = {
	total: 2,
	guilds: [{ id: 'g1', name: 'Night Owls', canManage: true, botJoined: true }]
};

describe('servers page load', () => {
	const fetch = vi.fn<typeof globalThis.fetch>();
	const event = (loggedIn = true, path = '/guilds') =>
		loadEvent<Event>({
			fetch,
			url: new URL(`https://wisp.test${path}`),
			parent: () => Promise.resolve({ user: loggedIn ? user : undefined })
		});

	beforeEach(() => getCurrentUserGuilds.mockReset());

	it("loads the user's servers", async () => {
		getCurrentUserGuilds.mockResolvedValue({ data: guilds, response: { status: 200 } });

		const result = await load(event());

		expect(getCurrentUserGuilds).toHaveBeenCalledWith({ fetch });
		expect(result).toEqual({ guilds });
	});

	it('sends a logged-out visitor to login without asking the API', async () => {
		const redirect = await redirectOf(() => load(event(false)));

		expect(redirect.location).toBe('/api/v1/auth/login?returnUrl=%2Fguilds');
		expect(getCurrentUserGuilds).not.toHaveBeenCalled();
	});

	it('sends the visitor to login when the session has expired', async () => {
		getCurrentUserGuilds.mockResolvedValue({ data: undefined, response: { status: 401 } });

		const redirect = await redirectOf(() => load(event()));

		expect(redirect.status).toBe(307);
		expect(redirect.location).toBe('/api/v1/auth/login?returnUrl=%2Fguilds');
	});

	it('fails with a bad gateway when the servers can’t be loaded', async () => {
		getCurrentUserGuilds.mockResolvedValue({ data: undefined, response: { status: 500 } });

		const error = await httpErrorOf(() => load(event()));

		expect(error.status).toBe(502);
		expect(error.body.message).toBe("Couldn't load your servers");
	});

	it('fails with a bad gateway when the API is unreachable', async () => {
		getCurrentUserGuilds.mockResolvedValue({ data: undefined, response: undefined });

		const error = await httpErrorOf(() => load(event()));

		expect(error.status).toBe(502);
	});
});
