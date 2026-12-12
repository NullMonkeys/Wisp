import { describe, expect, it } from 'vitest';

import type { WorkflowNodeDefinition } from '#lib/api/v1/types.gen.ts';
import {
	fits,
	fromFlow,
	inputsOf,
	keepOneWire,
	problemsOf,
	reach,
	templateParts,
	templateRoots,
	toFlow,
	type FlowEdge
} from './workflows.ts';

const sendMessage: WorkflowNodeDefinition = {
	type: 'action.send_message',
	kind: 'Action',
	title: 'Send message',
	description: '',
	inputs: [
		{ id: 'in', type: 'Exec', label: '' },
		{ id: 'channel', type: 'Channel', label: 'channel', literal: true }
	],
	outputs: [{ id: 'then', type: 'Exec', label: '' }],
	fields: [{ id: 'content', kind: 'Template', label: 'Message' }]
};

const memberJoin: WorkflowNodeDefinition = {
	type: 'trigger.member_join',
	kind: 'Trigger',
	title: 'Member joins server',
	description: '',
	outputs: [
		{ id: 'then', type: 'Exec', label: '' },
		{ id: 'member', type: 'Member', label: 'member' }
	]
};

const catalog = new Map([sendMessage, memberJoin].map((d) => [d.type, d]));

const wire = (
	source: string,
	sourceHandle: string,
	target: string,
	targetHandle: string,
	id = `${source}-${target}-${targetHandle}`
): FlowEdge => ({
	id,
	source,
	sourceHandle,
	target,
	targetHandle
});

describe('templates', () => {
	it('finds each placeholder root once', () => {
		expect(templateRoots('Hi {member}, {member.name} joined {channel}!')).toEqual([
			'member',
			'channel'
		]);
	});

	it('ignores text without placeholders and non-text values', () => {
		expect(templateRoots('Hello {} {1x}')).toEqual([]);
		expect(templateRoots(7)).toEqual([]);
	});

	it('splits text around placeholders', () => {
		expect(templateParts('Hi {member}!')).toEqual([
			{ text: 'Hi ', placeholder: false },
			{ text: '{member}', placeholder: true },
			{ text: '!', placeholder: false }
		]);
	});

	it('gives a node an input pin for each placeholder', () => {
		const ids = inputsOf(sendMessage, { content: 'Hi {member} in {channel}' }).map((p) => p.id);
		expect(ids).toEqual(['in', 'channel', 'tpl:member', 'tpl:channel']);
	});
});

describe('pins', () => {
	it('lets flow only go into flow', () => {
		expect(fits('Exec', 'Exec')).toBe(true);
		expect(fits('Exec', 'Member')).toBe(false);
		expect(fits('Member', 'Exec')).toBe(false);
	});

	it('lets data go into the same type or into placeholders', () => {
		expect(fits('Member', 'Member')).toBe(true);
		expect(fits('Channel', 'Any')).toBe(true);
		expect(fits('Member', 'Role')).toBe(false);
	});

	it('follows flow wires only', () => {
		const edges = [
			wire('a', 'then', 'b', 'in'),
			wire('b', 'then', 'c', 'in'),
			wire('a', 'member', 'd', 'member')
		];
		expect([...reach(edges, 'a')].sort()).toEqual(['a', 'b', 'c']);
	});

	it('keeps one wire into a data pin', () => {
		const old = wire('a', 'member', 'b', 'tpl:member', 'old');
		const added = wire('c', 'member', 'b', 'tpl:member', 'new');
		expect(keepOneWire([old, added], added, 'Member').map((e) => e.id)).toEqual(['new']);
	});

	it('keeps one wire out of a flow pin', () => {
		const old = wire('a', 'then', 'b', 'in', 'old');
		const added = wire('a', 'then', 'c', 'in', 'new');
		const other = wire('d', 'then', 'b', 'in', 'other');
		expect(keepOneWire([old, other, added], added, 'Exec').map((e) => e.id)).toEqual([
			'other',
			'new'
		]);
	});
});

describe('graphs', () => {
	it('round-trips through the canvas', () => {
		const graph = {
			nodes: [
				{ id: 't', type: 'trigger.member_join', x: 10, y: 20, values: {} },
				{ id: 'm', type: 'action.send_message', x: 300, y: 20, values: { content: 'Hi {member}' } }
			],
			edges: [
				{ from: 't', fromPin: 'then', to: 'm', toPin: 'in' },
				{ from: 't', fromPin: 'member', to: 'm', toPin: 'tpl:member' }
			]
		};

		const { nodes, edges } = toFlow(graph, catalog);

		expect(edges.map((e) => e.class)).toEqual(['wf-exec', 'wf-data']);
		expect(fromFlow(nodes, edges)).toEqual(graph);
	});
});

describe('problems', () => {
	it('groups publish errors by node', () => {
		const problems = problemsOf({
			errors: [
				{ name: 'nodes.n3', reason: 'Add role needs a role.' },
				{ name: 'nodes.n3', reason: 'Another one.' },
				{ name: 'workflow', reason: 'Add a trigger.' }
			]
		});

		expect(problems.byNode.get('n3')).toEqual(['Add role needs a role.', 'Another one.']);
		expect(problems.general).toEqual(['Add a trigger.']);
	});
});
