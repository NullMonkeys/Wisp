<script lang="ts">
	import './layout.css';
	import favicon from '#lib/assets/favicon.svg';

	import type { LayoutProps } from './$types';

	import { handleShortcut } from '#lib/shortcuts.ts';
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

	function onkeydown(event: KeyboardEvent) {
		handleShortcut(event, !!data.user);
	}
</script>

<svelte:head>
	<link rel="icon" href={favicon} />
</svelte:head>

<svelte:window {onkeydown} />

<ModeWatcher />
<Toaster />

{@render children()}
