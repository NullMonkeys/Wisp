import type { PageLoad } from './$types';
import { getCurrentUserGuilds } from '#lib/api/v1/sdk.gen.ts';
import { loginUrl } from '#lib/auth.ts';
import { error, redirect } from '@sveltejs/kit';

export const load: PageLoad = async ({ fetch, parent, url }) => {
	const { user } = await parent();
	if (!user) {
		const authError = url.searchParams.get('auth_error');
		redirect(307, authError ? `/?auth_error=${authError}` : loginUrl('/guilds'));
	}

	const { data, response } = await getCurrentUserGuilds({ fetch });

	if (response?.status === 401) redirect(307, loginUrl('/guilds'));
	if (!data) error(502, "Couldn't load your servers");

	return { guilds: data };
};
