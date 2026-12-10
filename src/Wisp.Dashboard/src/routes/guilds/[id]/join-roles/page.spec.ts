import { beforeEach, describe, expect, it, vi } from 'vitest';
import { httpErrorOf, loadEvent } from '#lib/testing/kit.ts';

const { getGuildRoles, getJoinRolesConfig } = vi.hoisted(() => ({
	getGuildRoles: vi.fn(),
	getJoinRolesConfig: vi.fn()
}));
vi.mock('#lib/api/v1/sdk.gen.ts', () => ({ getGuildRoles, getJoinRolesConfig }));

const { load } = await import('./+page');

type Event = Parameters<typeof load>[0];

const config = {
	enabled: true,
	roleIds: ['r1'],
	botRoleId: 'wisp',
	updatedAt: '2026-12-01T00:00:00Z'
};
const roles = [
	{
		id: 'r1',
		name: 'Member',
		color: 0,
		position: 1,
		hoist: false,
		managed: false,
		mentionable: false
	}
];

describe('join roles page load', () => {
	const fetch = vi.fn<typeof globalThis.fetch>();
	const depends = vi.fn();
	const event = () => loadEvent<Event>({ fetch, depends, params: { id: 'g1' } });

	beforeEach(() => {
		depends.mockReset();
		getJoinRolesConfig.mockReset();
		getGuildRoles.mockReset();
		getJoinRolesConfig.mockResolvedValue({ data: config });
		getGuildRoles.mockResolvedValue({ data: { total: 1, roles } });
	});

	it('loads the config and the roles of the guild', async () => {
		const result = await load(event());

		expect(getJoinRolesConfig).toHaveBeenCalledWith({ fetch, path: { id: 'g1' } });
		expect(getGuildRoles).toHaveBeenCalledWith({ fetch, path: { id: 'g1' } });
		expect(result).toEqual({ config, roles });
	});

	it('can be reloaded with invalidate("app:join-roles")', async () => {
		await load(event());

		expect(depends).toHaveBeenCalledWith('app:join-roles');
	});

	it('still loads without the role list', async () => {
		getGuildRoles.mockResolvedValue({ data: undefined, error: { status: 500 } });

		const result = await load(event());

		expect(result).toEqual({ config, roles: null });
	});

	it('fails with the status of the API when the config can’t be loaded', async () => {
		getJoinRolesConfig.mockResolvedValue({
			data: undefined,
			error: { status: 403 },
			response: new Response(null, { status: 403 })
		});

		const error = await httpErrorOf(() => load(event()));

		expect(error.status).toBe(403);
		expect(error.body.message).toBe("Couldn't load Join Roles settings");
	});

	it('fails with a bad gateway when the API is unreachable', async () => {
		getJoinRolesConfig.mockResolvedValue({ data: undefined, error: undefined });

		const error = await httpErrorOf(() => load(event()));

		expect(error.status).toBe(502);
	});
});
