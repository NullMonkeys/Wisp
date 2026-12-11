<script lang="ts" generics="TData">
	import type { Column } from '@tanstack/table-core';
	import { IconArrowDown, IconArrowUp, IconSelector } from '@tabler/icons-svelte';

	let { column, label }: { column: Column<TData, unknown>; label: string } = $props();

	let sorted = $derived(column.getIsSorted());
</script>

<button
	type="button"
	class="-mx-1 inline-flex items-center gap-1 rounded-sm px-1 hover:text-foreground focus-visible:ring-2 focus-visible:ring-ring/30 focus-visible:outline-none"
	onclick={column.getToggleSortingHandler()}
>
	{label}
	{#if sorted === 'asc'}
		<IconArrowUp class="size-3" />
	{:else if sorted === 'desc'}
		<IconArrowDown class="size-3" />
	{:else}
		<IconSelector class="size-3 opacity-50" />
	{/if}
</button>
