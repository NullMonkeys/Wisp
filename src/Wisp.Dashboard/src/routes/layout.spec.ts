import { beforeEach, describe, expect, it, vi } from 'vitest';
import { loadEvent } from '#lib/testing/kit.ts';

const { getCurrentUser } = vi.hoisted(() => ({ getCurrentUser: vi.fn() }));
vi.mock('#lib/api/v1/sdk.gen.ts', () => ({ getCurrentUser }));

const { load, prerender, ssr } = await import('./+layout');

type Event = Parameters<typeof load>[0];

describe('root layout load', () => {
	const fetch = vi.fn<typeof globalThis.fetch>();

	beforeEach(() => getCurrentUser.mockReset());

	it('renders in the browser only, from a prerendered shell', () => {
		expect(ssr).toBe(false);
		expect(prerender).toBe(true);
	});

	it('loads the current user with the load fetch', async () => {
		const user = { id: '1', username: 'alex', avatarUrl: 'https://cdn/a.png' };
		getCurrentUser.mockResolvedValue({ data: user });

		const result = await load(loadEvent<Event>({ fetch }));

		expect(getCurrentUser).toHaveBeenCalledWith({ fetch });
		expect(result).toEqual({ user });
	});

	it('has no user when the visitor is logged out', async () => {
		getCurrentUser.mockResolvedValue({ data: undefined, error: {}, response: { status: 401 } });

		const result = await load(loadEvent<Event>({ fetch }));

		expect(result).toEqual({ user: undefined });
	});
});
