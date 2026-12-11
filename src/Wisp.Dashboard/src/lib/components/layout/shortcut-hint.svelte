<script lang="ts">
	import * as DropdownMenu from '#lib/components/ui/dropdown-menu/index.ts';

	import type { Shortcut } from '#lib/shortcuts.ts';
	import { preferences } from '#lib/preferences.svelte.ts';

	let { shortcut }: { shortcut: Shortcut } = $props();
</script>

{#if preferences.shortcuts}
	<DropdownMenu.Shortcut aria-hidden="true">
		{#each shortcut.keys as key, i (i)}
			{key}
		{/each}
	</DropdownMenu.Shortcut>
{/if}
