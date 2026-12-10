<script lang="ts">
	import Logo from '#lib/components/layout/logo.svelte';

	import { page } from '$app/state';
	import { resolve } from '$app/paths';
	import { Button } from '#lib/components/ui/button/index.ts';
	import { IconArrowLeft, IconReload } from '@tabler/icons-svelte';

	let notFound = $derived(page.status === 404);
	let title = $derived(notFound ? 'Page not found' : 'Something went wrong');
	let message = $derived(
		notFound
			? "There's nothing at this address. It may have moved, or the link is wrong."
			: page.error?.message && page.error.message !== 'Internal Error'
				? page.error.message
				: 'An unexpected error happened. Try again, or come back later.'
	);
</script>

<svelte:head>
	<title>{title} | Wisp</title>
</svelte:head>

<main class="grid min-h-svh place-items-center px-4">
	<div class="flex max-w-md flex-col items-center gap-4 text-center">
		<a href={resolve('/(site)')} aria-label="Wisp home">
			<Logo class="size-12" sizes="48px" />
		</a>
		<div class="flex flex-col gap-2">
			<p class="text-sm text-muted-foreground">Error {page.status}</p>
			<h1 class="text-2xl font-semibold tracking-tight text-balance">{title}</h1>
			<p class="text-pretty text-muted-foreground">{message}</p>
		</div>
		<div class="mt-2 flex flex-wrap justify-center gap-2">
			<Button href={resolve('/(site)')}>
				<IconArrowLeft />
				Back to home
			</Button>
			{#if !notFound}
				<Button variant="outline" onclick={() => location.reload()}>
					<IconReload />
					Try again
				</Button>
			{/if}
		</div>
	</div>
</main>
