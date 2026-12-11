<script lang="ts">
	import './layout.css';
	import NavigationProgress from '#lib/components/layout/navigation-progress.svelte';
	import Shortcuts from '#lib/components/layout/shortcuts.svelte';

	import type { LayoutProps } from './$types';

	import { authErrorToast } from '#lib/auth.ts';
	import { afterNavigate, goto } from '$app/navigation';
	import { page } from '$app/state';
	import { ModeWatcher } from 'mode-watcher';
	import { Toaster } from '#lib/components/ui/sonner/index.ts';
	import { toast } from 'svelte-sonner';

	let { children, data }: LayoutProps = $props();

	afterNavigate(({ to }) => {
		const error = to && authErrorToast(to.url);
		if (!error) return;

		toast[error.type](error.title, { description: error.description });

		const url = new URL(to.url);
		url.searchParams.delete('auth_error');

		// eslint-disable-next-line svelte/no-navigation-without-resolve
		void goto(url, { state: page.state, replace: true });
	});
</script>

<ModeWatcher />
<Toaster />
<NavigationProgress />
<Shortcuts signedIn={!!data.user} />

{@render children()}
