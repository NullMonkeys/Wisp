import type { PageLoad } from './$types';
import { requireUser } from '#lib/auth.ts';

export const load: PageLoad = async ({ parent, url }) => {
	await requireUser({ parent, url });
};
