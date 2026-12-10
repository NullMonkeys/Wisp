import type { PageLoad } from './$types';
import { getCurrentUserGuilds } from '#lib/api/v1/sdk.gen.ts';
import { loginUrl, requireUser } from '#lib/auth.ts';
import { error, redirect } from '@sveltejs/kit';

export const load: PageLoad = async ({ fetch, parent, url }) => {
	await requireUser({ parent, url });

	const { data, response } = await getCurrentUserGuilds({ fetch });

	if (response?.status === 401) redirect(307, loginUrl(url.pathname));
	if (!data) error(502, "Couldn't load your servers");

	return { guilds: data };
};
