<script lang="ts">
	import { Badge } from '#lib/components/ui/badge/index.ts';

	import type { WorkflowNodeDefinition, WorkflowPinType } from '#lib/api/v1/types.gen.ts';

	import { nodeIcon, TRIGGER_TILE } from './icons.ts';
	import { fits, inputsOf, defaultValues } from '#lib/workflows.ts';
	import { IconSearch } from '@tabler/icons-svelte';

	let {
		nodes,
		hasTrigger,
		wireType,
		onlyTriggers = false,
		x,
		y,
		onpick,
		onclose
	}: {
		nodes: WorkflowNodeDefinition[];
		hasTrigger: boolean;
		wireType: WorkflowPinType | null;
		onlyTriggers?: boolean;
		x: number;
		y: number;
		onpick: (def: WorkflowNodeDefinition) => void;
		onclose: () => void;
	} = $props();

	let query = $state('');

	const groups = [
		{ kind: 'Trigger', label: 'Triggers' },
		{ kind: 'Condition', label: 'Conditions' },
		{ kind: 'Action', label: 'Actions' }
	] as const;

	let shown = $derived(
		groups
			.map((g) => ({
				...g,
				items: nodes.filter((n) => {
					if (n.kind !== g.kind || (onlyTriggers && n.kind !== 'Trigger')) return false;
					if (!onlyTriggers && hasTrigger && n.kind === 'Trigger') return false;
					const q = query.trim().toLowerCase();
					if (q && !`${n.title} ${n.description}`.toLowerCase().includes(q)) return false;
					if (!wireType) return true;
					return (
						n.kind !== 'Trigger' &&
						inputsOf(n, defaultValues(n)).some((p) => fits(wireType, p.type))
					);
				})
			}))
			.filter((g) => g.items.length)
	);

	let first = $derived(shown.flatMap((g) => g.items).find((n) => usable(n)));

	function usable(n: WorkflowNodeDefinition) {
		return n.available !== false && !(n.kind === 'Trigger' && hasTrigger);
	}

	function focus(el: HTMLInputElement) {
		el.focus();
	}

	function onkeydown(e: KeyboardEvent) {
		if (e.key === 'Escape') onclose();
		if (e.key === 'Enter' && first) onpick(first);
	}
</script>

<button
	type="button"
	class="absolute inset-0 z-20 cursor-default"
	aria-label="Close the node menu"
	onclick={onclose}
></button>
<div
	class="absolute z-30 flex max-h-96 w-72 flex-col overflow-hidden rounded-lg bg-popover text-popover-foreground shadow-lg ring-1 ring-foreground/10"
	style:left="{x}px"
	style:top="{y}px"
	role="dialog"
	aria-label="Add a node"
>
	<label class="flex h-9 shrink-0 items-center gap-2 border-b px-2.5 text-muted-foreground">
		<IconSearch class="size-4" />
		<input
			use:focus
			bind:value={query}
			{onkeydown}
			class="h-full min-w-0 flex-1 bg-transparent text-xs text-foreground outline-none"
			placeholder="Search nodes"
			aria-label="Search nodes"
		/>
	</label>
	{#if onlyTriggers}
		<p class="px-3 pt-2 text-[0.6875rem] text-muted-foreground">Pick what starts this workflow.</p>
	{:else if wireType}
		<p class="px-3 pt-2 text-[0.6875rem] text-muted-foreground">
			Pick a node to connect the wire to.
		</p>
	{/if}
	<div class="min-h-0 flex-1 overflow-y-auto p-1">
		{#each shown as group (group.kind)}
			<p
				class="px-2 pt-2 pb-1 text-[0.625rem] font-semibold tracking-wide text-muted-foreground uppercase"
			>
				{group.label}
			</p>
			{#each group.items as item (item.type)}
				{@const Icon = nodeIcon(item.type)}
				<button
					type="button"
					class="flex w-full items-start gap-2.5 rounded-md px-2 py-1.5 text-left hover:bg-muted disabled:opacity-50 disabled:hover:bg-transparent"
					disabled={!usable(item)}
					onclick={() => onpick(item)}
				>
					<span
						class={[
							'grid size-6.5 shrink-0 place-items-center rounded-md',
							item.kind === 'Trigger' ? TRIGGER_TILE : 'bg-muted'
						]}
					>
						<Icon class="size-3.5" />
					</span>
					<span class="flex min-w-0 flex-col">
						<span class="flex items-center gap-1.5 text-xs font-medium">
							{item.title}
							{#if item.available === false}<Badge variant="secondary">Coming soon</Badge>{/if}
						</span>
						<span class="text-[0.6875rem] leading-snug text-muted-foreground">
							{item.kind === 'Trigger' && hasTrigger && item.available !== false
								? 'This workflow already has a trigger'
								: item.description}
						</span>
					</span>
				</button>
			{/each}
		{:else}
			<p class="p-3 text-xs text-muted-foreground">No nodes match that.</p>
		{/each}
	</div>
</div>
