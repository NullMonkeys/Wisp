<script lang="ts">
	import Header from '#lib/components/layout/header.svelte';
	import Footer from '#lib/components/layout/footer.svelte';

	import { page } from '$app/state';

	import type { LayoutProps } from './$types';

	let { children, data }: LayoutProps = $props();
</script>

<div class="flex min-h-svh flex-col">
	<Header user={data.user} />
	<div class="flex-1">
		{@render children()}
	</div>
	{#if page.route.id === '/(site)'}
		<Footer />
	{/if}
</div>
