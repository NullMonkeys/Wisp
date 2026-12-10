<script lang="ts">
	import { untrack } from 'svelte';
	import { fly } from 'svelte/transition';
	import { cubicOut } from 'svelte/easing';
	import { ms } from './motion.ts';

	let { value }: { value: number } = $props();

	// rolls up when the number grows and down when it shrinks, like an odometer
	let direction = $state(1);
	let previous = untrack(() => value);

	$effect.pre(() => {
		if (value === previous) return;
		direction = value > previous ? 1 : -1;
		previous = value;
	});

	const roll = (offset: number) => ({
		y: offset * 0.75 + 'em',
		duration: ms(300),
		easing: cubicOut
	});
</script>

<!-- both numbers share one grid cell while they swap, and the overflow clips them -->
<span class="inline-grid overflow-hidden tabular-nums">
	{#key value}
		<span class="[grid-area:1/1]" in:fly={roll(direction)} out:fly={roll(-direction)}>
			{value}
		</span>
	{/key}
</span>
