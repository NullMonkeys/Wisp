import type { PageLoad } from './$types';

import {
	getGuildChannels,
	getGuildRoles,
	getWorkflow,
	listWorkflowNodes,
	listWorkflowRuns
} from '#lib/api/v1/sdk.gen.ts';
import { failureStatus } from '#lib/api/status.ts';
import { error } from '@sveltejs/kit';

export const load: PageLoad = async ({ fetch, params }) => {
	const path = { id: params.id, workflowId: params.workflowId };

	const [workflow, catalog, runs, channels, roles] = await Promise.all([
		getWorkflow({ fetch, path }),
		listWorkflowNodes({ fetch, path: { id: params.id } }),
		listWorkflowRuns({ fetch, path }),
		getGuildChannels({ fetch, path: { id: params.id } }),
		getGuildRoles({ fetch, path: { id: params.id } })
	]);

	if (!workflow.data) error(failureStatus(workflow), "Couldn't load this workflow");
	if (!catalog.data) error(failureStatus(catalog), "Couldn't load the workflow nodes");

	return {
		workflow: workflow.data,
		nodes: catalog.data.nodes,
		maxNodes: catalog.data.maxNodes,
		runs: runs.data?.runs ?? [],
		channels: channels.data ?? null,
		roles: roles.data?.roles ?? null
	};
};
