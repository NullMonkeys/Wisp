<script lang="ts">
	import Header from '#lib/components/layout/header.svelte';
	import Footer from '#lib/components/layout/footer.svelte';
	import PixelField from '#lib/components/layout/pixel-field.svelte';

	import { page } from '$app/state';

	import type { LayoutProps } from './$types';

	let { children, data }: LayoutProps = $props();
</script>

<div class="relative isolate flex min-h-svh flex-col">
	<PixelField drift class="absolute inset-x-0 top-0 -z-10 h-140 mask-b-from-40% mask-b-to-100%" />
	<Header user={data.user} />
	<div class="flex-1">
		{@render children()}
	</div>
	{#if page.route.id === '/(site)'}
		<Footer />
	{/if}
</div>
