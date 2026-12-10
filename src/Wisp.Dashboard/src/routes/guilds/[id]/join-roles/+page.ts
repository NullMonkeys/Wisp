import type { PageLoad } from './$types';

import { getGuildRoles, getJoinRolesConfig } from '#lib/api/v1/sdk.gen.ts';
import { failureStatus } from '#lib/api/status.ts';
import { error } from '@sveltejs/kit';

export const load: PageLoad = async ({ fetch, params, depends }) => {
	depends('app:join-roles');

	const [config, roles] = await Promise.all([
		getJoinRolesConfig({ fetch, path: { id: params.id } }),
		getGuildRoles({ fetch, path: { id: params.id } })
	]);

	if (!config.data) error(failureStatus(config), "Couldn't load Join Roles settings");

	return {
		config: config.data,
		roles: roles.data?.roles ?? null
	};
};
