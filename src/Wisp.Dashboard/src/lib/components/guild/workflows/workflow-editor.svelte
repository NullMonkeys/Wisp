<script lang="ts">
	import { useSvelteFlow } from '@xyflow/svelte';
	import { untrack } from 'svelte';

	import * as Dialog from '#lib/components/ui/dialog/index.ts';
	import * as DropdownMenu from '#lib/components/ui/dropdown-menu/index.ts';
	import { Button } from '#lib/components/ui/button/index.ts';
	import { Input } from '#lib/components/ui/input/index.ts';
	import { Spinner } from '#lib/components/ui/spinner/index.ts';
	import { Switch } from '#lib/components/ui/switch/index.ts';
	import { Textarea } from '#lib/components/ui/textarea/index.ts';

	import PixelButton from '#lib/components/pixel-button.svelte';
	import NodeInspector from './node-inspector.svelte';
	import RunsPanel from './runs-panel.svelte';
	import WorkflowCanvas from './workflow-canvas.svelte';
	import WorkflowStatus from './workflow-status.svelte';

	import type {
		ChannelListResponse,
		RoleDto,
		WorkflowDto,
		WorkflowNodeDefinition,
		WorkflowRunDto,
		WorkflowStatus as Status
	} from '#lib/api/v1/types.gen.ts';
	import {
		deleteWorkflow,
		discardWorkflowChanges,
		publishWorkflow,
		saveWorkflowDraft,
		testWorkflow,
		toggleWorkflow
	} from '#lib/api/v1/sdk.gen.ts';
	import { setEditor } from './context.ts';
	import {
		edgeClass,
		fromFlow,
		inputsOf,
		nextNodeId,
		outputType,
		problemsOf,
		reach,
		stripMentions,
		templateRoots,
		toFlow,
		TEMPLATE_PREFIX,
		type FlowEdge,
		type FlowNode,
		type Problems,
		type Values
	} from '#lib/workflows.ts';
	import {
		IconAlertTriangle,
		IconArrowBackUp,
		IconCheck,
		IconDots,
		IconHistory,
		IconPlayerPlay,
		IconRoute,
		IconTrash
	} from '@tabler/icons-svelte';
	import { goto } from '$app/navigation';
	import { resolve } from '$app/paths';
	import { toast } from 'svelte-sonner';

	let {
		guildId,
		workflow,
		catalogNodes,
		maxNodes,
		runs: initialRuns,
		channels,
		roles
	}: {
		guildId: string;
		workflow: WorkflowDto;
		catalogNodes: WorkflowNodeDefinition[];
		maxNodes: number;
		runs: WorkflowRunDto[];
		channels: ChannelListResponse | null;
		roles: RoleDto[] | null;
	} = $props();

	const flow = useSvelteFlow();
	const start = untrack(() => ({ workflow, guildId, catalogNodes, initialRuns, channels, roles }));
	const path = { id: start.guildId, workflowId: start.workflow.id };
	const catalog = new Map(start.catalogNodes.map((n) => [n.type, n]));
	const initial = toFlow(start.workflow.draft, catalog);

	let nodes = $state.raw<FlowNode[]>(initial.nodes);
	let edges = $state.raw<FlowEdge[]>(initial.edges);
	let selected = $state<string | null>(null);

	let name = $state(start.workflow.name);
	let description = $state(start.workflow.description ?? '');
	let status = $state<Status>(start.workflow.status);
	let enabled = $state(!!start.workflow.enabled);
	let version = $state(start.workflow.version);

	let runs = $state<WorkflowRunDto[]>(start.initialRuns);
	let activeRun = $state<string | null>(null);
	let runsOpen = $state(false);
	let problems = $state<Problems>({ byNode: new Map(), general: [] });

	let saving = $state(false);
	let dirty = $state(false);
	let conflict = $state(false);
	let busy = $state<'publish' | 'test' | 'toggle' | 'discard' | 'delete' | null>(null);
	let confirmDelete = $state(false);
	let saveTimer: ReturnType<typeof setTimeout> | undefined;
	let saveQueued = false;

	const ch = start.channels;
	const channelNames = new Map(
		[
			...(ch?.text ?? []),
			...(ch?.voice ?? []),
			...(ch?.categories ?? []),
			...(ch?.announcement ?? [])
		].map((c) => [c.id, c.name ?? 'unnamed'])
	);
	const roleNames = new Map((start.roles ?? []).map((r) => [r.id, r.name]));

	const options = {
		text: [...(ch?.text ?? []), ...(ch?.announcement ?? [])].map((c) => ({
			value: c.id,
			label: `# ${c.name}`
		})),
		voice: (ch?.voice ?? []).map((c) => ({ value: c.id, label: c.name ?? 'unnamed' })),
		categories: (ch?.categories ?? []).map((c) => ({ value: c.id, label: c.name ?? 'unnamed' })),
		roles: (start.roles ?? []).map((r) => ({ value: r.id, label: `@${r.name}` }))
	};

	let run = $derived(activeRun ? runs.find((r) => r.id === activeRun) : undefined);
	let selectedNode = $derived(selected ? nodes.find((n) => n.id === selected) : undefined);
	let selectedDef = $derived(selectedNode ? catalog.get(selectedNode.data.type) : undefined);
	let problemCount = $derived(
		[...problems.byNode.values()].flat().length + problems.general.length
	);
	let trigger = $derived(nodes.find((n) => catalog.get(n.data.type)?.kind === 'Trigger'));

	setEditor({
		catalog,
		get edges() {
			return edges;
		},
		get problems() {
			return problems.byNode;
		},
		get run() {
			return run ? { steps: new Map(run.steps.map((s) => [s.nodeId, s])), done: true } : null;
		},
		channelName: (id) => channelNames.get(id),
		roleName: (id) => roleNames.get(id)
	});

	$effect(() => {
		const steps = run?.steps;
		const path: string[] = [];
		if (steps) {
			for (let i = 0; i < steps.length - 1; i++) {
				const edge = edges.find(
					(e) =>
						e.source === steps[i].nodeId &&
						e.sourceHandle === steps[i].output &&
						e.target === steps[i + 1].nodeId
				);
				if (edge) path.push(edge.id);
			}
		}
		const painted = edges.map((e) => {
			const base = edgeClass(outputType(catalog, nodes, e.source, e.sourceHandle ?? ''));
			const cls = steps ? `${base} ${path.includes(e.id) ? 'wf-path' : 'wf-dim'}` : base;
			return e.class === cls ? e : { ...e, class: cls };
		});
		if (painted.some((e, i) => e !== edges[i])) edges = painted;
	});

	function touch() {
		dirty = true;
		if (status === 'Published') status = 'Changed';
		clearTimeout(saveTimer);
		saveTimer = setTimeout(() => void save(), 700);
	}

	async function save() {
		clearTimeout(saveTimer);
		if (!dirty || conflict) return;
		if (saving) {
			saveQueued = true;
			return;
		}
		saving = true;
		dirty = false;
		try {
			const { data, error, response } = await saveWorkflowDraft({
				path,
				body: {
					name: name.trim() || start.workflow.name,
					description,
					draft: fromFlow(nodes, edges),
					version
				}
			});
			if (data) {
				version = data.version;
				status = data.status;
			} else if (response?.status === 409) {
				conflict = true;
				toast.error('This workflow changed somewhere else', {
					description: 'Reload the page to get the latest version. Your last edits weren’t saved.',
					duration: Infinity
				});
			} else {
				dirty = true;
				toast.error('Couldn’t save the draft', {
					description: error?.errors?.[0]?.reason ?? error?.detail ?? 'Try again in a moment.'
				});
			}
		} finally {
			saving = false;
		}
		if (saveQueued) {
			saveQueued = false;
			await save();
		}
	}

	async function flush() {
		await save();
		while (saving) await new Promise((r) => setTimeout(r, 50));
	}

	function applyWorkflow(data: WorkflowDto) {
		version = data.version;
		status = data.status;
		enabled = !!data.enabled;
	}

	async function publish() {
		busy = 'publish';
		try {
			await flush();
			const { data, error } = await publishWorkflow({ path });
			if (!data) {
				problems = problemsOf(error);
				toast.error('Fix the problems first', {
					description: `${problemCount} problem${problemCount === 1 ? '' : 's'} to fix before this can go live.`
				});
				return;
			}
			const first = status === 'Draft';
			applyWorkflow(data);
			problems = { byNode: new Map(), general: [] };
			toast.success(first ? 'Published and turned on' : 'Changes published');
		} finally {
			busy = null;
		}
	}

	async function test() {
		busy = 'test';
		try {
			await flush();
			const { data, error } = await testWorkflow({ path });
			if (!data) {
				toast.error('Couldn’t test the workflow', {
					description:
						error?.errors?.map((e) => e.reason).join('\n') ||
						error?.detail ||
						'Try again in a moment.'
				});
				return;
			}
			runs = [data, ...runs];
			activeRun = data.id;
			runsOpen = true;
			const failed = data.steps.find((s) => s.failed);
			if (failed) toast.error('The test stopped', { description: failed.note ?? undefined });
			else toast.success('Test finished', { description: 'Nothing changed in Discord.' });
		} finally {
			busy = null;
		}
	}

	async function toggle(value: boolean) {
		busy = 'toggle';
		try {
			const { data, error } = await toggleWorkflow({ path, body: { enabled: value } });
			if (!data) {
				toast.error(value ? 'Couldn’t turn it on' : 'Couldn’t turn it off', {
					description: error?.errors?.[0]?.reason ?? error?.detail ?? 'Try again in a moment.'
				});
				return;
			}
			applyWorkflow(data);
			toast.success(value ? 'Turned on' : 'Turned off');
		} finally {
			busy = null;
		}
	}

	async function discard() {
		busy = 'discard';
		try {
			clearTimeout(saveTimer);
			dirty = false;
			const { data } = await discardWorkflowChanges({ path });
			if (!data) {
				toast.error('Couldn’t discard the changes');
				return;
			}
			applyWorkflow(data);
			const graph = toFlow(data.draft, catalog);
			nodes = graph.nodes;
			edges = graph.edges;
			selected = null;
			problems = { byNode: new Map(), general: [] };
			toast.success('Changes discarded');
		} finally {
			busy = null;
		}
	}

	async function remove() {
		busy = 'delete';
		try {
			clearTimeout(saveTimer);
			dirty = false;
			const { response } = await deleteWorkflow({ path });
			if (!response?.ok) {
				toast.error('Couldn’t delete the workflow');
				return;
			}
			toast.success(`Deleted ${name}`);
			await goto(resolve('/guilds/[id]/workflows', { id: start.guildId }));
		} finally {
			busy = null;
		}
	}

	function setValues(id: string, values: Values) {
		const node = nodes.find((n) => n.id === id);
		const def = node && catalog.get(node.data.type);
		if (!node || !def) return;

		nodes = nodes.map((n) => (n.id === id ? { ...n, data: { ...n.data, values } } : n));

		const pins = new Set(inputsOf(def, values).map((p) => p.id));
		let next = edges.filter(
			(e) =>
				e.target !== id || !e.targetHandle?.startsWith(TEMPLATE_PREFIX) || pins.has(e.targetHandle)
		);

		for (const root of def.fields
			?.filter((f) => f.kind === 'Template')
			.flatMap((f) => templateRoots(values[f.id])) ?? []) {
			const pin = TEMPLATE_PREFIX + root;
			if (next.some((e) => e.target === id && e.targetHandle === pin)) continue;
			const source = nodes
				.filter(
					(n) =>
						n.id !== id &&
						catalog.get(n.data.type)?.outputs?.some((o) => o.id === root && o.type !== 'Exec') &&
						reach(next, n.id).has(id)
				)
				.sort((a, b) => b.position.x - a.position.x)[0];
			if (source) {
				next = [
					...next,
					{
						id: `${source.id}.${root}-${id}.${pin}`,
						source: source.id,
						sourceHandle: root,
						target: id,
						targetHandle: pin,
						class: 'wf-data'
					}
				];
			}
		}

		edges = next;
		touch();
	}

	function removeNode(id: string) {
		nodes = nodes.filter((n) => n.id !== id);
		edges = edges.filter((e) => e.source !== id && e.target !== id);
		selected = null;
		touch();
	}

	function duplicateNode(id: string) {
		const node = nodes.find((n) => n.id === id);
		if (!node || nodes.length >= maxNodes) return;
		const copy: FlowNode = {
			id: nextNodeId(nodes),
			type: 'workflow',
			position: { x: node.position.x + 32, y: node.position.y + 32 },
			data: { type: node.data.type, values: structuredClone($state.snapshot(node.data.values)) },
			selected: true
		};
		nodes = [...nodes.map((n) => ({ ...n, selected: false })), copy];
		selected = copy.id;
		touch();
	}

	function showNode(id: string) {
		nodes = nodes.map((n) => ({ ...n, selected: n.id === id }));
		selected = id;
		const node = nodes.find((n) => n.id === id);
		if (node)
			void flow.setCenter(node.position.x + 108, node.position.y + 70, { zoom: 1, duration: 300 });
	}

	function noteText(text: string) {
		return stripMentions(text, {
			channel: (id) => channelNames.get(id) ?? 'unknown',
			role: (id) => roleNames.get(id) ?? 'unknown'
		});
	}
</script>

<div class="flex h-[calc(100svh-3rem)] min-h-[560px] flex-col md:h-[calc(100svh-4rem)]">
	<div class="flex flex-wrap items-center gap-2 border-b border-dashed px-3 py-2">
		<span class="grid size-7 shrink-0 place-items-center rounded-md bg-muted">
			<IconRoute class="size-4" />
		</span>
		<h1 class="truncate text-sm font-semibold">{name}</h1>
		<WorkflowStatus {status} {enabled} />
		<span
			class="inline-flex items-center gap-1 text-[0.6875rem] text-muted-foreground"
			aria-live="polite"
		>
			{#if saving}
				<Spinner class="size-3" /> Saving…
			{:else if conflict}
				Not saved
			{:else}
				<IconCheck class="size-3" /> Saved
			{/if}
		</span>

		<div class="ml-auto flex flex-wrap items-center gap-1.5">
			{#if problemCount}
				<DropdownMenu.Root>
					<DropdownMenu.Trigger>
						{#snippet child({ props })}
							<Button {...props} variant="ghost" class="text-destructive">
								<IconAlertTriangle data-icon="inline-start" />
								{problemCount} problem{problemCount === 1 ? '' : 's'}
							</Button>
						{/snippet}
					</DropdownMenu.Trigger>
					<DropdownMenu.Content align="end" class="w-80">
						<DropdownMenu.Label>Fix these to publish</DropdownMenu.Label>
						{#each problems.general as problem (problem)}
							<DropdownMenu.Item class="items-start whitespace-normal">{problem}</DropdownMenu.Item>
						{/each}
						{#each [...problems.byNode] as [id, list] (id)}
							{#each list as problem (problem)}
								<DropdownMenu.Item
									class="items-start whitespace-normal"
									onSelect={() => showNode(id)}
								>
									<IconAlertTriangle class="mt-0.5 text-destructive" />
									{problem}
								</DropdownMenu.Item>
							{/each}
						{/each}
					</DropdownMenu.Content>
				</DropdownMenu.Root>
			{/if}
			<Button
				variant="ghost"
				aria-pressed={runsOpen}
				class="aria-pressed:bg-muted"
				onclick={() => (runsOpen = !runsOpen)}
			>
				<IconHistory data-icon="inline-start" />
				Runs
			</Button>
			<Button variant="outline" disabled={busy !== null || !trigger} onclick={test}>
				{#if busy === 'test'}<Spinner data-icon="inline-start" />{:else}<IconPlayerPlay
						data-icon="inline-start"
					/>{/if}
				Test run
			</Button>
			{#if status !== 'Draft'}
				<label class="flex items-center gap-1.5 px-1 text-xs font-medium">
					{enabled ? 'On' : 'Off'}
					<Switch
						checked={enabled}
						disabled={busy !== null}
						aria-label="Run this workflow"
						onCheckedChange={toggle}
					/>
				</label>
			{/if}
			<PixelButton
				busy={busy === 'publish'}
				disabled={busy !== null || conflict || status === 'Published'}
				onclick={publish}
			>
				{status === 'Draft' ? 'Publish' : status === 'Changed' ? 'Publish changes' : 'Published'}
			</PixelButton>
			<DropdownMenu.Root>
				<DropdownMenu.Trigger>
					{#snippet child({ props })}
						<Button {...props} variant="ghost" size="icon" aria-label="More actions">
							<IconDots />
						</Button>
					{/snippet}
				</DropdownMenu.Trigger>
				<DropdownMenu.Content align="end" class="w-52">
					<DropdownMenu.Item disabled={status !== 'Changed' || busy !== null} onSelect={discard}>
						<IconArrowBackUp />
						Discard changes
					</DropdownMenu.Item>
					<DropdownMenu.Separator />
					<DropdownMenu.Item variant="destructive" onSelect={() => (confirmDelete = true)}>
						<IconTrash />
						Delete workflow
					</DropdownMenu.Item>
				</DropdownMenu.Content>
			</DropdownMenu.Root>
		</div>
	</div>

	<div class="flex min-h-0 flex-1 flex-col md:flex-row">
		<div class="flex min-h-[420px] min-w-0 flex-1 flex-col">
			<div class="min-h-0 flex-1">
				<WorkflowCanvas bind:nodes bind:edges bind:selected {catalog} {maxNodes} onchange={touch} />
			</div>
			{#if runsOpen}
				<RunsPanel
					runs={runs.map((r) => ({
						...r,
						steps: r.steps.map((s) => ({ ...s, note: s.note ? noteText(s.note) : s.note }))
					}))}
					active={activeRun}
					onpick={(id: string | null) => (activeRun = id)}
					onclose={() => {
						runsOpen = false;
						activeRun = null;
					}}
				/>
			{/if}
		</div>

		<aside
			class="shrink-0 overflow-y-auto border-t md:w-80 md:border-t-0 md:border-l"
			aria-label="Details"
		>
			{#if selectedNode && selectedDef}
				{@const step = run?.steps.find((s) => s.nodeId === selectedNode.id)}
				<NodeInspector
					node={selectedNode}
					def={selectedDef}
					{nodes}
					{edges}
					{catalog}
					{options}
					problems={problems.byNode.get(selectedNode.id) ?? []}
					step={step ? { ...step, note: step.note ? noteText(step.note) : step.note } : undefined}
					skipped={!!run && !step}
					onvalues={(values: Values) => setValues(selectedNode.id, values)}
					ondisconnect={(edgeId) => {
						edges = edges.filter((e) => e.id !== edgeId);
						touch();
					}}
					onduplicate={() => duplicateNode(selectedNode.id)}
					ondelete={() => removeNode(selectedNode.id)}
				/>
			{:else}
				<div class="flex flex-col gap-4 p-4">
					<div class="flex flex-col gap-1.5">
						<label for="workflow-name" class="text-xs font-medium">Name</label>
						<Input
							id="workflow-name"
							bind:value={name}
							maxlength={64}
							oninput={touch}
							autocomplete="off"
						/>
					</div>
					<div class="flex flex-col gap-1.5">
						<label for="workflow-description" class="text-xs font-medium">Description</label>
						<Textarea
							id="workflow-description"
							rows={3}
							maxlength={500}
							bind:value={description}
							oninput={touch}
						/>
					</div>
					<div class="flex flex-col gap-2 rounded-lg p-3 ring-1 ring-border">
						<div><WorkflowStatus {status} {enabled} /></div>
						<p class="text-xs/relaxed text-muted-foreground">
							{#if status === 'Draft'}
								Drafts never run. Test it as often as you like, then publish to turn it on.
							{:else if status === 'Changed'}
								Members still get the published version. Publish to make your edits live, or discard
								them.
							{:else if enabled}
								Live. Your next edits stay in a draft until you publish them.
							{:else}
								Published but turned off, so it doesn’t run.
							{/if}
						</p>
						{#if status === 'Changed'}
							<div>
								<Button variant="outline" disabled={busy !== null} onclick={discard}>
									<IconArrowBackUp data-icon="inline-start" />
									Discard changes
								</Button>
							</div>
						{/if}
					</div>
					<dl class="flex flex-col gap-1.5 border-t border-dashed pt-3 text-xs">
						<div class="flex justify-between gap-3">
							<dt class="text-muted-foreground">Trigger</dt>
							<dd class="font-medium">
								{trigger ? catalog.get(trigger.data.type)?.title : 'None yet'}
							</dd>
						</div>
						<div class="flex justify-between gap-3">
							<dt class="text-muted-foreground">Nodes</dt>
							<dd class="font-medium tabular-nums">{nodes.length} of {maxNodes}</dd>
						</div>
						<div class="flex justify-between gap-3">
							<dt class="text-muted-foreground">Runs kept</dt>
							<dd class="font-medium tabular-nums">{runs.length}</dd>
						</div>
					</dl>
					<p class="text-[0.6875rem]/relaxed text-muted-foreground">
						Select a node to change what it does. Drag from a pin to connect it, or drop a wire on
						empty canvas to add a node that fits.
					</p>
				</div>
			{/if}
		</aside>
	</div>
</div>

<Dialog.Root bind:open={confirmDelete}>
	<Dialog.Content>
		<Dialog.Header>
			<Dialog.Title>Delete {name}?</Dialog.Title>
			<Dialog.Description>
				Wisp stops running it and deletes its run history. You can’t undo this.
			</Dialog.Description>
		</Dialog.Header>
		<Dialog.Footer>
			<Button variant="outline" onclick={() => (confirmDelete = false)}>Cancel</Button>
			<Button variant="destructive" disabled={busy === 'delete'} onclick={remove}>
				{#if busy === 'delete'}<Spinner data-icon="inline-start" />{/if}
				Delete workflow
			</Button>
		</Dialog.Footer>
	</Dialog.Content>
</Dialog.Root>
