import type { Edge, Node } from '@xyflow/svelte';

import type {
	ProblemDetails,
	WorkflowGraph,
	WorkflowNodeDefinition,
	WorkflowPin,
	WorkflowPinType,
	WorkflowStatus
} from '#lib/api/v1/types.gen.ts';

export const TEMPLATE_PREFIX = 'tpl:';
export const RUN_PIN = 'in';

export type Values = Record<string, unknown>;
export type FlowNodeData = { type: string; values: Values };
export type FlowNode = Node<FlowNodeData, 'workflow'>;
export type FlowEdge = Edge;
export type Catalog = Map<string, WorkflowNodeDefinition>;

export function ids(value: unknown): string[] {
	if (typeof value === 'string') return value ? [value] : [];
	return Array.isArray(value) ? value.filter((v): v is string => typeof v === 'string') : [];
}

const PLACEHOLDER = /\{([a-zA-Z][a-zA-Z0-9_]*)(?:\.[a-zA-Z_]+)?\}/g;

export const PIN_GLYPHS: Record<WorkflowPinType, string> = {
	Exec: 'M2 2h4.6L10.4 6 6.6 10H2z',
	Member: 'M6 2a4 4 0 1 1 0 8a4 4 0 1 1 0-8z',
	Channel: 'M3 2h6a1 1 0 0 1 1 1v6a1 1 0 0 1-1 1H3a1 1 0 0 1-1-1V3a1 1 0 0 1 1-1z',
	Role: 'M6 1.6 10.4 6 6 10.4 1.6 6z',
	Text: 'M3.5 3.5h5a2.5 2.5 0 0 1 0 5h-5a2.5 2.5 0 0 1 0-5z',
	Time: 'M6 1.75 9.7 3.9v4.2L6 10.25 2.3 8.1V3.9z',
	Message: 'M2.5 2.5h7v5.5H5.5L2.5 10z',
	Number: 'M6 1.8 10.4 9.8H1.6z',
	Emoji: 'M6 1.5 7.3 4.6 10.5 4.8 8 6.9 8.8 10.2 6 8.4 3.2 10.2 4 6.9 1.5 4.8 4.7 4.6z',
	Any: 'M6 2a4 4 0 1 1 0 8a4 4 0 1 1 0-8z'
};

export const STATUS: Record<WorkflowStatus, { label: string; dot: string; badge: string }> = {
	Draft: { label: 'Draft', dot: 'hollow', badge: 'draft' },
	Published: { label: 'Published', dot: 'full', badge: 'live' },
	Changed: { label: 'Unpublished changes', dot: 'half', badge: 'live' }
};

export function templateRoots(text: unknown): string[] {
	if (typeof text !== 'string') return [];
	return [...new Set([...text.matchAll(PLACEHOLDER)].map((m) => m[1]))];
}

export function templateParts(text: string): { text: string; placeholder: boolean }[] {
	const parts: { text: string; placeholder: boolean }[] = [];
	let last = 0;
	for (const m of text.matchAll(PLACEHOLDER)) {
		if (m.index > last) parts.push({ text: text.slice(last, m.index), placeholder: false });
		parts.push({ text: m[0], placeholder: true });
		last = m.index + m[0].length;
	}
	if (last < text.length) parts.push({ text: text.slice(last), placeholder: false });
	return parts;
}

export function inputsOf(def: WorkflowNodeDefinition, values: Values): WorkflowPin[] {
	const roots = new Set(
		(def.fields ?? [])
			.filter((f) => f.kind === 'Template')
			.flatMap((f) => templateRoots(values[f.id]))
	);
	return [
		...(def.inputs ?? []),
		...[...roots].map((r) => ({
			id: TEMPLATE_PREFIX + r,
			type: 'Any' as const,
			label: `{${r}}`,
			required: true
		}))
	];
}

export function defaultValues(def: WorkflowNodeDefinition): Values {
	return Object.fromEntries(
		(def.fields ?? []).filter((f) => f.default != null).map((f) => [f.id, f.default])
	);
}

export function fits(from: WorkflowPinType, to: WorkflowPinType) {
	if (from === 'Exec' || to === 'Exec') return from === to;
	return to === 'Any' || to === from;
}

export function reach(edges: readonly FlowEdge[], start: string) {
	const seen = new Set([start]);
	const queue = [start];
	while (queue.length) {
		const id = queue.shift()!;
		for (const e of edges) {
			if (e.source === id && e.targetHandle === RUN_PIN && !seen.has(e.target)) {
				seen.add(e.target);
				queue.push(e.target);
			}
		}
	}
	return seen;
}

export function edgeClass(type: WorkflowPinType | undefined) {
	return type === 'Exec' ? 'wf-exec' : 'wf-data';
}

export function outputType(
	catalog: Catalog,
	nodes: readonly FlowNode[],
	nodeId: string,
	pin: string
) {
	const node = nodes.find((n) => n.id === nodeId);
	return node && catalog.get(node.data.type)?.outputs?.find((p) => p.id === pin)?.type;
}

export function toFlow(graph: WorkflowGraph, catalog: Catalog) {
	const nodes: FlowNode[] = (graph.nodes ?? []).map((n) => ({
		id: n.id,
		type: 'workflow',
		position: { x: n.x ?? 0, y: n.y ?? 0 },
		data: { type: n.type, values: { ...(n.values ?? {}) } }
	}));
	const edges: FlowEdge[] = (graph.edges ?? []).map((e) => ({
		id: `${e.from}.${e.fromPin}-${e.to}.${e.toPin}`,
		source: e.from,
		sourceHandle: e.fromPin,
		target: e.to,
		targetHandle: e.toPin,
		class: edgeClass(outputType(catalog, nodes, e.from, e.fromPin))
	}));
	return { nodes, edges };
}

export function fromFlow(nodes: readonly FlowNode[], edges: readonly FlowEdge[]): WorkflowGraph {
	return {
		nodes: nodes.map((n) => ({
			id: n.id,
			type: n.data.type,
			x: Math.round(n.position.x),
			y: Math.round(n.position.y),
			values: n.data.values
		})),
		edges: edges.map((e) => ({
			from: e.source,
			fromPin: e.sourceHandle ?? '',
			to: e.target,
			toPin: e.targetHandle ?? ''
		}))
	};
}

export function keepOneWire(
	edges: readonly FlowEdge[],
	added: FlowEdge,
	type: WorkflowPinType | undefined
) {
	return edges.filter((e) => {
		if (e.id === added.id) return true;
		if (type === 'Exec')
			return !(e.source === added.source && e.sourceHandle === added.sourceHandle);
		return !(e.target === added.target && e.targetHandle === added.targetHandle);
	});
}

export function nextNodeId(nodes: readonly FlowNode[]) {
	let i = nodes.length + 1;
	while (nodes.some((n) => n.id === `n${i}`)) i++;
	return `n${i}`;
}

export type Problems = { byNode: Map<string, string[]>; general: string[] };

export function problemsOf(problem: ProblemDetails | undefined): Problems {
	const byNode = new Map<string, string[]>();
	const general: string[] = [];
	for (const e of problem?.errors ?? []) {
		const id = /^nodes\.(.+)$/.exec(e.name ?? '')?.[1];
		const reason = e.reason ?? 'Something is wrong here.';
		if (id) byNode.set(id, [...(byNode.get(id) ?? []), reason]);
		else general.push(reason);
	}
	if (!problem?.errors?.length && problem?.detail) general.push(problem.detail);
	return { byNode, general };
}

export function stripMentions(
	text: string,
	names: { channel: (id: string) => string; role: (id: string) => string }
) {
	return text
		.replace(/<#(\d+)>/g, (_, id: string) => `#${names.channel(id)}`)
		.replace(/<@&(\d+)>/g, (_, id: string) => `@${names.role(id)}`)
		.replace(/<@(\d+)>/g, '@member');
}
