<script lang="ts">
	import { cn } from '#lib/utils.js';
	import type { SVGAttributes } from 'svelte/elements';

	let {
		class: className,
		role = 'status',
		'aria-label': ariaLabel = 'Loading',
		...restProps
	}: SVGAttributes<SVGSVGElement> = $props();

	const ring = [
		[0, 0],
		[1, 0],
		[2, 0],
		[3, 0],
		[3, 1],
		[3, 2],
		[3, 3],
		[2, 3],
		[1, 3],
		[0, 3],
		[0, 2],
		[0, 1]
	];
</script>

<svg
	{role}
	aria-label={ariaLabel}
	viewBox="0 0 16 16"
	fill="currentColor"
	shape-rendering="crispEdges"
	class={cn('size-4', className)}
	{...restProps}
>
	{#each ring as [x, y], i (i)}
		<rect x={x * 4 + 0.5} y={y * 4 + 0.5} width="3" height="3" style:--i={i % 6} />
	{/each}
</svg>

<style>
	svg {
		--frame: 80ms;
	}

	rect {
		opacity: 0.12;
		animation: vortex calc(var(--frame) * 6) steps(1, end) infinite;
		animation-delay: calc(var(--frame) * (var(--i) - 6));
	}

	@keyframes vortex {
		0% {
			opacity: 1;
		}
		16.667% {
			opacity: 0.6;
		}
		33.333% {
			opacity: 0.3;
		}
		50%,
		100% {
			opacity: 0.12;
		}
	}

	@media (prefers-reduced-motion: reduce) {
		svg {
			--frame: 250ms;
		}
	}
</style>
