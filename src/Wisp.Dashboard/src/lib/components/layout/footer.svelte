<script lang="ts">
	import { onMount } from 'svelte';
	import { IconArrowUpRight } from '@tabler/icons-svelte';

	import { getVersion } from '#lib/api/v1/sdk.gen.ts';
	import type { GetVersionResponse } from '#lib/api/v1/types.gen.ts';

	const repo = 'https://github.com/NullMonkeys/Wisp';

	const links = [
		{ text: 'Docs', href: 'https://wisp.docs.nullmonkeys.com' },
		{ text: 'GitHub', href: repo },
		{ text: 'Releases', href: `${repo}/releases` }
	];

	let version = $state<GetVersionResponse>();

	onMount(() => {
		getVersion()
			.then(({ data }) => (version = data))
			.catch(() => {});
	});
</script>

<footer class="border-t">
	<div
		class="mx-auto flex w-full max-w-250 flex-wrap items-center justify-between gap-4 px-4 py-6 text-sm text-muted-foreground"
	>
		<div class="flex flex-wrap items-center gap-x-2 gap-y-1">
			<span>MIT License</span>
			{#if version}
				<span aria-hidden="true">·</span>
				<span class="tabular-nums">v{version.current}</span>
				{#if version.updateAvailable && version.latest && version.releaseUrl}
					<a
						href={version.releaseUrl}
						target="_blank"
						rel="external noopener"
						class="inline-flex items-center gap-0.5 font-medium text-foreground underline-offset-4 hover:underline"
					>
						v{version.latest} available
						<IconArrowUpRight class="size-3.5" aria-hidden="true" />
					</a>
				{/if}
			{/if}
		</div>
		<nav class="flex gap-4">
			{#each links as link (link.href)}
				<a href={link.href} target="_blank" rel="external noopener" class="hover:text-foreground">
					{link.text}
				</a>
			{/each}
		</nav>
	</div>
</footer>
