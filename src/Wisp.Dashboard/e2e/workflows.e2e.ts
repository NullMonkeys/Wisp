import type { Page } from '@playwright/test';
import type {
	WorkflowDto,
	WorkflowListResponse,
	WorkflowRunDto
} from '../src/lib/api/v1/types.gen';
import catalog from './support/workflow-nodes.json' with { type: 'json' };
import { expect, test } from './support/fixtures';
import { problem, type MockApi } from './support/mock-api';

const ID = '0193b3a0-0000-7000-8000-000000000001';
const BASE = '/api/v1/guilds/1/workflows';
const EDITOR = `/guilds/1/workflows/${ID}`;

const workflow = (overrides: Partial<WorkflowDto> = {}): WorkflowDto => ({
	id: ID,
	name: 'New member check',
	description: null,
	status: 'Draft',
	enabled: false,
	version: 7,
	draft: {
		nodes: [
			{ id: 'n1', type: 'trigger.member_join', x: 40, y: 200, values: { ignoreBots: true } },
			{ id: 'n2', type: 'action.add_role', x: 320, y: 120, values: { role: '802' } },
			{
				id: 'n3',
				type: 'action.send_message',
				x: 600,
				y: 120,
				values: {
					channel: '903',
					content: 'Welcome, {member}!',
					pingMembers: true,
					pingRoles: false
				}
			}
		],
		edges: [
			{ from: 'n1', fromPin: 'then', to: 'n2', toPin: 'in' },
			{ from: 'n2', fromPin: 'then', to: 'n3', toPin: 'in' },
			{ from: 'n1', fromPin: 'member', to: 'n2', toPin: 'member' },
			{ from: 'n1', fromPin: 'member', to: 'n3', toPin: 'tpl:member' }
		]
	},
	...overrides
});

function mockWorkflows(api: MockApi, current = workflow()) {
	const list: WorkflowListResponse = {
		max: 25,
		workflows: [
			{
				id: ID,
				name: current.name,
				status: current.status,
				enabled: current.enabled,
				triggerType: 'trigger.member_join',
				nodeCount: current.draft.nodes?.length ?? 0
			},
			{
				id: '0193b3a0-0000-7000-8000-000000000002',
				name: 'Game night reminder',
				status: 'Published',
				enabled: true,
				triggerType: 'trigger.schedule',
				nodeCount: 2
			}
		]
	};
	api.override('GET', BASE, { status: 200, body: list });
	api.override('GET', `${BASE}/nodes`, { status: 200, body: catalog });
	api.override('GET', `${BASE}/${ID}`, { status: 200, body: current });
	api.override('GET', `${BASE}/${ID}/runs`, { status: 200, body: { runs: [] } });
	api.override('PUT', `${BASE}/${ID}`, (request) => {
		const body = request.body as Pick<WorkflowDto, 'name' | 'draft'>;
		current = { ...current, ...body, version: current.version + 1 };
		return { status: 200, body: current };
	});
	return () => current;
}

const node = (page: Page, title: string) => page.locator('.wf-node').filter({ hasText: title });

test('lists workflows, and drafts can’t be switched on', async ({ page, api }) => {
	mockWorkflows(api);

	await page.goto('/guilds/1/workflows');

	await expect(page).toHaveTitle('Workflows | Night Owls | Wisp');
	await expect(page.getByRole('link', { name: 'New member check' })).toBeVisible();
	await expect(page.getByRole('switch', { name: 'Run New member check' })).toBeDisabled();
	await expect(page.getByRole('switch', { name: 'Run Game night reminder' })).toBeChecked();
});

test('shows the graph and the selected node’s settings', async ({ page, api }) => {
	mockWorkflows(api);

	await page.goto(EDITOR);

	await expect(node(page, 'Member joins server')).toBeVisible();
	await expect(node(page, 'Add roles')).toContainText('@Member');
	await expect(node(page, 'Send message')).toContainText('# general');
	await expect(page.locator('.svelte-flow__edge')).toHaveCount(4);

	await node(page, 'Send message').locator('.wf-head').click();
	await expect(
		page.getByLabel('Details').getByRole('heading', { name: 'Send message' })
	).toBeVisible();
	await expect(page.getByLabel('Details')).toContainText('from Member joins server › member');

	await page.screenshot({ path: 'test-results/workflow-editor.png' });
});

test('typing a placeholder adds a pin and saves the wire to it', async ({ page, api }) => {
	const current = mockWorkflows(api);
	await page.goto(EDITOR);

	await node(page, 'Send message').locator('.wf-head').click();
	await page.getByLabel('Message', { exact: true }).fill('Welcome, {member}! Say hi in {channel}');

	await expect(
		node(page, 'Send message').locator('.wf-label', { hasText: '{channel}' })
	).toBeVisible();
	await expect.poll(() => api.count('PUT', `${BASE}/${ID}`)).toBeGreaterThan(0);
	expect(current().draft.nodes?.find((n) => n.id === 'n3')?.values?.content).toBe(
		'Welcome, {member}! Say hi in {channel}'
	);
});

test('add roles takes several roles', async ({ page, api }) => {
	const current = mockWorkflows(api);
	await page.goto(EDITOR);

	await node(page, 'Add roles').locator('.wf-head').click();
	await page.locator('#wf-n2-role').click();
	await page.getByRole('option', { name: '@Newcomer' }).click();
	await page.keyboard.press('Escape');

	await expect(node(page, 'Add roles')).toContainText('@Member, @Newcomer');
	await expect
		.poll(() => current().draft.nodes?.find((n) => n.id === 'n2')?.values?.role)
		.toEqual(['802', '803']);
});

test('publish problems are shown on the node', async ({ page, api }) => {
	mockWorkflows(api);
	api.override('POST', `${BASE}/${ID}/publish`, {
		status: 400,
		body: {
			...problem(400),
			errors: [{ name: 'nodes.n2', reason: 'Add roles needs at least one role.' }]
		}
	});
	await page.goto(EDITOR);

	await page.getByRole('button', { name: 'Publish', exact: true }).click();

	await expect(node(page, 'Add roles')).toHaveClass(/is-problem/);
	await expect(page.getByRole('button', { name: '1 problem' })).toBeVisible();
});

test('publishing turns a draft on', async ({ page, api }) => {
	mockWorkflows(api);
	api.override('POST', `${BASE}/${ID}/publish`, {
		status: 200,
		body: workflow({ status: 'Published', enabled: true, version: 8 })
	});
	await page.goto(EDITOR);

	await page.getByRole('button', { name: 'Publish', exact: true }).click();

	await expect(page.getByRole('button', { name: 'Published' })).toBeDisabled();
	await expect(page.getByRole('switch', { name: 'Run this workflow' })).toBeChecked();
});

test('a test run paints its path', async ({ page, api }) => {
	mockWorkflows(api);
	const run: WorkflowRunDto = {
		id: 'r1',
		test: true,
		status: 'Succeeded',
		summary: 'sam joined',
		durationMs: 4,
		createdAt: new Date().toISOString(),
		steps: [
			{ nodeId: 'n1', output: 'then', note: 'Ran.' },
			{ nodeId: 'n2', output: 'then', note: 'Would give <@1> <@&802>.', milliseconds: 1 }
		]
	};
	api.override('POST', `${BASE}/${ID}/test`, { status: 200, body: run });
	await page.goto(EDITOR);

	await page.getByRole('button', { name: 'Test run' }).click();

	await expect(page.getByRole('region', { name: 'Runs' })).toContainText('sam joined');
	await expect(node(page, 'Send message')).toHaveClass(/is-skipped/);
	await node(page, 'Add roles').locator('.wf-head').click();
	await expect(page.getByLabel('Details')).toContainText('Would give @member @Member.');
});

test('a new workflow asks only for a name and opens empty', async ({ page, api }) => {
	mockWorkflows(api, workflow({ draft: { nodes: [], edges: [] } }));
	api.override('POST', BASE, {
		status: 201,
		body: workflow({ draft: { nodes: [], edges: [] } })
	});
	await page.goto('/guilds/1/workflows');

	await page.getByRole('button', { name: 'New workflow' }).click();
	await page.getByLabel('Name').fill('Welcome');
	await page.getByRole('button', { name: 'Create draft' }).click();

	await expect(page).toHaveURL(EDITOR);
	expect(api.requests('POST', BASE)[0].body).toEqual({ name: 'Welcome' });
	await expect(page.getByText('Add a trigger', { exact: true })).toBeVisible();

	await page.getByRole('button', { name: 'Add trigger' }).click();
	await expect(page.getByRole('dialog', { name: 'Add a node' })).not.toContainText('Send message');
	await page.screenshot({ path: 'test-results/workflow-empty.png' });
	await page.getByRole('button', { name: /Member joins server/ }).click();

	await expect(node(page, 'Member joins server')).toHaveClass(/k-trigger/);
	await expect(page.getByText('Add a trigger', { exact: true })).toBeHidden();
	await page.getByRole('button', { name: 'Add node' }).click();
	await page.getByRole('button', { name: /Send message/ }).click();
	await page.screenshot({ path: 'test-results/workflow-trigger.png' });
});
