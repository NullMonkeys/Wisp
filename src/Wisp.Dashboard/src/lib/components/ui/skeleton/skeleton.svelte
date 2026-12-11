<script lang="ts">
	import { cn, type WithElementRef, type WithoutChildren } from "#lib/utils.js";
	import type { HTMLAttributes } from "svelte/elements";

	let {
		ref = $bindable(null),
		class: className,
		...restProps
	}: WithoutChildren<WithElementRef<HTMLAttributes<HTMLDivElement>>> = $props();
</script>

<div
	bind:this={ref}
	data-slot="skeleton"
	class={cn("skeleton bg-muted relative overflow-hidden rounded-md", className)}
	{...restProps}
></div>

<style>
	.skeleton::before,
	.skeleton::after {
		content: '';
		position: absolute;
		inset: 0;
		background-size: 300% 100%;
		animation: dither 1.4s steps(28) infinite;
	}

	.skeleton::before {
		background-image: linear-gradient(
			90deg,
			transparent 33%,
			color-mix(in oklch, var(--foreground) 14%, transparent) 33% 67%,
			transparent 67%
		);
		mask: conic-gradient(#000 25%, transparent 0) 0 0 / 4px 4px;
	}

	.skeleton::after {
		background-image: linear-gradient(
			90deg,
			transparent 42%,
			color-mix(in oklch, var(--foreground) 14%, transparent) 42% 58%,
			transparent 58%
		);
		mask: conic-gradient(transparent 25%, #000 0 50%, transparent 0 75%, #000 0) 0 0 / 4px 4px;
	}

	@keyframes dither {
		from {
			background-position: 100% 0;
		}
		to {
			background-position: 0 0;
		}
	}

	@media (prefers-reduced-motion: reduce) {
		.skeleton::before,
		.skeleton::after {
			animation: none;
		}
	}
</style>
