<script lang="ts">
	import { navigating } from '$app/state';

	// how long a navigation runs before the bar shows, so instant ones don't flash it
	const showAfter = 150;

	let progress = $state(0);
	let visible = $state(false);
	let hideTimer: ReturnType<typeof setTimeout> | undefined;

	const loading = $derived(navigating.to !== null);

	const block = 4;
	let width = $state(0);
	let filled = $derived(Math.round((progress * width) / block) * block);

	$effect(() => {
		if (!loading) return;

		let creep: ReturnType<typeof setInterval> | undefined;
		const showTimer = setTimeout(() => {
			clearTimeout(hideTimer);
			visible = true;
			progress = 0.1;
			// never reaches the end on its own: it slows down the closer it gets
			creep = setInterval(() => (progress += (0.9 - progress) * 0.1), 200);
		}, showAfter);

		return () => {
			clearTimeout(showTimer);
			clearInterval(creep);
			if (!visible) return;

			progress = 1;
			hideTimer = setTimeout(() => {
				visible = false;
				hideTimer = setTimeout(() => (progress = 0), 300);
			}, 200);
		};
	});
</script>

<svelte:window bind:innerWidth={width} />

<div
	role="progressbar"
	aria-label="Loading page"
	aria-hidden={!visible}
	class={[
		'pointer-events-none fixed top-0 left-0 z-50 h-[3px]',
		'bg-[repeating-linear-gradient(90deg,var(--primary)_0_3px,transparent_3px_4px)]',
		'transition-opacity duration-200 motion-reduce:transition-none',
		visible ? 'opacity-100' : 'opacity-0 duration-300'
	]}
	style:width="{filled}px"
></div>
