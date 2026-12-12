import type { PageLoad } from './$types';

import { listWorkflowNodes, listWorkflows } from '#lib/api/v1/sdk.gen.ts';
import { failureStatus } from '#lib/api/status.ts';
import { error } from '@sveltejs/kit';

export const load: PageLoad = async ({ fetch, params, depends }) => {
	depends('app:workflows');

	const [list, catalog] = await Promise.all([
		listWorkflows({ fetch, path: { id: params.id } }),
		listWorkflowNodes({ fetch, path: { id: params.id } })
	]);

	if (!list.data) error(failureStatus(list), "Couldn't load workflows");

	return {
		list: list.data,
		nodes: catalog.data?.nodes ?? []
	};
};
