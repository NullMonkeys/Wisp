<script lang="ts">
	import { navigating } from '$app/state';

	// how long a navigation runs before the bar shows, so instant ones don't flash it
	const showAfter = 150;

	let progress = $state(0);
	let visible = $state(false);
	let hideTimer: ReturnType<typeof setTimeout> | undefined;

	const loading = $derived(navigating.to !== null);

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

<div
	role="progressbar"
	aria-label="Loading page"
	aria-hidden={!visible}
	class={[
		'pointer-events-none fixed inset-x-0 top-0 z-50 h-0.5 origin-left bg-primary',
		'transition-[transform,opacity] duration-200 ease-out motion-reduce:transition-none',
		visible ? 'opacity-100' : 'opacity-0 duration-300'
	]}
	style:transform="scaleX({progress})"
></div>
