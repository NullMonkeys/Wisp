<script lang="ts">
	import {
		Controls,
		MiniMap,
		Panel,
		SvelteFlow,
		useSvelteFlow,
		type Connection,
		type OnConnectEnd
	} from '@xyflow/svelte';
	import '@xyflow/svelte/dist/base.css';
	import './workflows.css';

	import { Button } from '#lib/components/ui/button/index.ts';

	import AddNodeMenu from './add-node-menu.svelte';
	import WorkflowNode from './workflow-node.svelte';
	import { TRIGGER_TILE } from './icons.ts';

	import type { WorkflowNodeDefinition, WorkflowPinType } from '#lib/api/v1/types.gen.ts';
	import {
		defaultValues,
		edgeClass,
		fits,
		inputsOf,
		keepOneWire,
		nextNodeId,
		outputType,
		reach,
		type Catalog,
		type FlowEdge,
		type FlowNode
	} from '#lib/workflows.ts';
	import { IconBolt, IconPlus } from '@tabler/icons-svelte';

	let {
		nodes = $bindable(),
		edges = $bindable(),
		catalog,
		maxNodes,
		selected = $bindable(),
		onchange
	}: {
		nodes: FlowNode[];
		edges: FlowEdge[];
		catalog: Catalog;
		maxNodes: number;
		selected: string | null;
		onchange: () => void;
	} = $props();

	const flow = useSvelteFlow();
	const nodeTypes = { workflow: WorkflowNode };

	type Pending = { nodeId: string; pin: string; type: WorkflowPinType };
	let menu = $state<{
		onlyTriggers?: boolean;
		x: number;
		y: number;
		at: { x: number; y: number };
		pending: Pending | null;
	} | null>(null);
	let host = $state<HTMLDivElement>();

	let fitted = false;

	$effect(() => {
		if (fitted || !nodes.length || !nodes.every((n) => n.measured?.width)) return;
		fitted = true;
		void flow.fitView({ maxZoom: 1, padding: '56px' });
	});

	let hasTrigger = $derived(nodes.some((n) => catalog.get(n.data.type)?.kind === 'Trigger'));

	function pinType(nodeId: string, pin: string, side: 'source' | 'target') {
		if (side === 'source') return outputType(catalog, nodes, nodeId, pin);
		const node = nodes.find((n) => n.id === nodeId);
		const def = node && catalog.get(node.data.type);
		return def && inputsOf(def, node.data.values).find((p) => p.id === pin)?.type;
	}

	function isValidConnection(c: FlowEdge | Connection) {
		if (c.source === c.target) return false;
		const from = pinType(c.source, c.sourceHandle ?? '', 'source');
		const to = pinType(c.target, c.targetHandle ?? '', 'target');
		if (!from || !to || !fits(from, to)) return false;
		return from !== 'Exec' || !reach(edges, c.target).has(c.source);
	}

	function onconnect(c: Connection) {
		const type = pinType(c.source, c.sourceHandle ?? '', 'source');
		const added = edges.findLast(
			(e) =>
				e.source === c.source &&
				e.target === c.target &&
				e.sourceHandle === c.sourceHandle &&
				e.targetHandle === c.targetHandle
		);
		if (!added) return;
		added.class = edgeClass(type);
		edges = keepOneWire(edges, added, type);
		onchange();
	}

	const onconnectend: OnConnectEnd = (event, state) => {
		if (state.isValid || state.toNode || !state.fromHandle || state.fromHandle.type !== 'source')
			return;
		const type = pinType(state.fromHandle.nodeId, state.fromHandle.id ?? '', 'source');
		if (!type) return;
		const point = 'changedTouches' in event ? event.changedTouches[0] : event;
		open(point.clientX, point.clientY, {
			nodeId: state.fromHandle.nodeId,
			pin: state.fromHandle.id ?? '',
			type
		});
	};

	function open(clientX: number, clientY: number, pending: Pending | null) {
		if (!host) return;
		const box = host.getBoundingClientRect();
		menu = {
			x: Math.min(Math.max(8, clientX - box.left), box.width - 296),
			y: Math.min(Math.max(8, clientY - box.top), box.height - 392),
			at: flow.screenToFlowPosition({ x: clientX, y: clientY }),
			pending
		};
	}

	function openFromButton(onlyTriggers = false) {
		if (!host) return;
		const box = host.getBoundingClientRect();
		const center = flow.screenToFlowPosition({
			x: box.left + box.width / 2,
			y: box.top + box.height / 2
		});
		menu = {
			x: onlyTriggers ? Math.max(8, box.width / 2 - 144) : 12,
			y: onlyTriggers ? Math.max(8, box.height / 2 - 80) : 48,
			at: { x: center.x - 110, y: center.y - 60 },
			pending: null,
			onlyTriggers
		};
	}

	function freeSpot(x: number, y: number) {
		const taken = (px: number) =>
			nodes.some(
				(n) =>
					Math.abs(n.position.x - px) < 232 &&
					Math.abs(n.position.y - y) < (n.measured?.height ?? 140)
			);
		while (taken(x)) x += 272;
		return { x, y };
	}

	function add(def: WorkflowNodeDefinition) {
		if (!menu || nodes.length >= maxNodes) return;
		const values = defaultValues(def);
		const node: FlowNode = {
			id: nextNodeId(nodes),
			type: 'workflow',
			position: freeSpot(Math.round(menu.at.x), Math.round(menu.at.y)),
			data: { type: def.type, values },
			selected: true
		};
		nodes = [...nodes.map((n) => ({ ...n, selected: false })), node];

		const pending = menu.pending;
		if (pending) {
			const pin = inputsOf(def, values).find((p) => fits(pending.type, p.type));
			if (pin) {
				node.position = { x: node.position.x, y: node.position.y - 59 };
				const wire: FlowEdge = {
					id: `${pending.nodeId}.${pending.pin}-${node.id}.${pin.id}`,
					source: pending.nodeId,
					sourceHandle: pending.pin,
					target: node.id,
					targetHandle: pin.id,
					class: edgeClass(pending.type)
				};
				edges = keepOneWire([...edges, wire], wire, pending.type);
			}
		}

		selected = node.id;
		menu = null;
		onchange();
	}
</script>

<div class="wf-canvas relative size-full" bind:this={host}>
	<SvelteFlow
		bind:nodes
		bind:edges
		{nodeTypes}
		{isValidConnection}
		{onconnect}
		{onconnectend}
		minZoom={0.3}
		maxZoom={1.75}
		snapGrid={[8, 8]}
		deleteKey={['Backspace', 'Delete']}
		defaultEdgeOptions={{ type: 'default' }}
		proOptions={{ hideAttribution: true }}
		onnodedragstop={() => onchange()}
		ondelete={() => {
			selected = null;
			onchange();
		}}
		onselectionchange={({ nodes: picked }) =>
			(selected = picked.length === 1 ? picked[0].id : null)}
		onpanecontextmenu={({ event }) => {
			event.preventDefault();
			open(event.clientX, event.clientY, null);
		}}
	>
		<Panel position="top-left">
			<div class="flex items-center gap-2.5">
				<Button variant="outline" class="bg-background shadow-sm" onclick={() => openFromButton()}>
					<IconPlus data-icon="inline-start" />
					Add node
				</Button>
				<span class="hidden text-[0.6875rem] text-muted-foreground sm:inline">
					or right-click the canvas
				</span>
			</div>
		</Panel>
		<Controls showLock={false} />
		<MiniMap
			pannable
			zoomable
			nodeClass={(n) =>
				catalog.get((n as FlowNode).data.type)?.kind === 'Trigger' ? 'wf-mini-trigger' : ''}
		/>
	</SvelteFlow>
	{#if !hasTrigger && !menu}
		<div class="pointer-events-none absolute inset-0 z-10 grid place-items-center p-6">
			<div
				class="pointer-events-auto flex max-w-xs flex-col items-center gap-3 rounded-xl border border-dashed border-amber-500/60 bg-background/90 px-6 py-5 text-center shadow-sm backdrop-blur dark:border-amber-400/50"
			>
				<span class={['grid size-9 place-items-center rounded-lg', TRIGGER_TILE]}>
					<IconBolt class="size-4.5" />
				</span>
				<div class="flex flex-col gap-1">
					<p class="text-sm font-semibold">Add a trigger</p>
					<p class="text-xs/relaxed text-muted-foreground">
						Every workflow starts with one. It decides when the workflow runs.
					</p>
				</div>
				<Button onclick={() => openFromButton(true)}>
					<IconPlus data-icon="inline-start" />
					Add trigger
				</Button>
			</div>
		</div>
	{/if}
	{#if menu}
		<AddNodeMenu
			nodes={[...catalog.values()]}
			{hasTrigger}
			wireType={menu.pending?.type ?? null}
			onlyTriggers={menu.onlyTriggers ?? false}
			x={menu.x}
			y={menu.y}
			onpick={add}
			onclose={() => (menu = null)}
		/>
	{/if}
</div>
