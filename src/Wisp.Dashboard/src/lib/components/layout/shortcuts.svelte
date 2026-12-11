<script lang="ts">
	import { goto } from '$app/navigation';
	import { resolve } from '$app/paths';
	import { mode, setMode } from 'mode-watcher';
	import { logOut } from '#lib/auth.ts';
	import { preferences } from '#lib/preferences.svelte.ts';

	let { signedIn }: { signedIn: boolean } = $props();

	let leader = false;
	let timer: ReturnType<typeof setTimeout> | undefined;

	function typing(target: EventTarget | null) {
		return (
			target instanceof HTMLElement &&
			(target.isContentEditable || !!target.closest('input, textarea, select'))
		);
	}

	function onkeydown(event: KeyboardEvent) {
		if (!preferences.shortcuts || event.defaultPrevented || event.repeat || typing(event.target))
			return;
		if (event.metaKey || event.ctrlKey || event.altKey) return;

		if (leader) {
			leader = false;
			clearTimeout(timer);
			if (event.shiftKey) return;
			if (event.code === 'KeyH') {
				event.preventDefault();
				void goto(resolve('/(site)'));
			} else if (event.code === 'KeyD' && signedIn) {
				event.preventDefault();
				void goto(resolve('/(site)/guilds'));
			}
			return;
		}

		if (event.shiftKey && event.code === 'KeyT') {
			event.preventDefault();
			setMode(mode.current === 'dark' ? 'light' : 'dark');
		} else if (event.shiftKey && event.code === 'KeyQ' && signedIn) {
			event.preventDefault();
			void logOut();
		} else if (!event.shiftKey && event.code === 'KeyG') {
			leader = true;
			timer = setTimeout(() => (leader = false), 1000);
		}
	}
</script>

<svelte:window {onkeydown} />
