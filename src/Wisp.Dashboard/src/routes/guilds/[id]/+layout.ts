import type { LayoutLoad } from './$types';

import { getCurrentUserGuilds, getGuild } from '#lib/api/v1/sdk.gen.ts';
import { failureStatus } from '#lib/api/status.ts';
import { requireUser } from '#lib/auth.ts';
import { error } from '@sveltejs/kit';

// guild ids aren't known at build time; these pages are served through the SPA fallback (200.html)
export const prerender = false;

export const load: LayoutLoad = async ({ fetch, parent, url, params }) => {
	const user = await requireUser({ parent, url });

	const [guild, { data: userGuilds }] = await Promise.all([
		getGuild({ fetch, path: { id: params.id } }),
		getCurrentUserGuilds({ fetch })
	]);

	if (!guild.data) error(failureStatus(guild));

	return {
		user,
		guild: guild.data,
		guilds: userGuilds?.guilds.filter((g) => g.canManage && g.botJoined) ?? []
	};
};
