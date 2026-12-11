import type { PageLoad } from './$types';
import { requireUser } from '#lib/auth.ts';
import { listApiKeys } from '#lib/api/v1/sdk.gen.ts';

export const load: PageLoad = async ({ parent, url, fetch, depends }) => {
	depends('app:api-keys');
	await requireUser({ parent, url });

	const { data } = await listApiKeys({ fetch });
	return { apiKeys: data ?? null };
};
