import { getCurrentUser } from '#lib/api/v1/sdk.gen.ts';
import type { LayoutLoad } from './$types';

export const ssr = false;
export const prerender = true;

export const load: LayoutLoad = async ({ fetch }) => {
	const { data } = await getCurrentUser({ fetch });

	return {
		user: data
	};
};
